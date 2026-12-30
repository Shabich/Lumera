using System.Text.Json;

namespace Lumera.Core;

/// <summary>Le compagnon lié : un seul par joueur, rangé avec son identité et non avec un monde.</summary>
public sealed record CompanionData(Species Species, string Name, long BondedMs, int Rides = 0, double Seconds = 0)
{
    public const int MaxName = 16;
    public const double SecondsPerLevel = 600;

    /// <summary>La robe de la bête apprivoisée ; absente dans les anciennes sauvegardes.</summary>
    public int? Variant { get; init; }

    /// <summary>La robe qu'on lui voit : sans robe enregistrée, la date du lien en choisit une, toujours la même.</summary>
    public int Look => Creatures.LookOf(Species, Variant ?? (int)(BondedMs % 840));

    /// <summary>La force du lien, de 1 à 5 : un cran toutes les dix minutes passées sur son dos.</summary>
    public int Strength => 1 + (int)Math.Clamp(Seconds / SecondsPerLevel, 0, 4);

    public string StrengthName => Strength switch
    {
        1 => "naissant", 2 => "confiant", 3 => "complice", 4 => "profond", _ => "inséparable",
    };

    public static bool IsMount(Species s) => Saddles.All.ContainsKey(s);

    public static int FavoriteFood(Species s) => s switch
    {
        Species.FeeDragon or Species.CerfCerisier => Items.Baie,
        Species.Orque or Species.RaieNuages => Items.Nectar,
        Species.Basilic or Species.AigleTonnerre or Species.LoupGivre or Species.PanthereLiane => Items.Ragout,
        Species.LionAile or Species.DauphinComete => Items.Poisson,
        Species.RaieManteau or Species.HomardForteresse => Items.PoissonGrille,
        Species.TortueMarine => Items.Graines,
        Species.TortueMontagne => Items.Baie,
        _ => Items.Galette,
    };

    public static CompanionData? Load(string path)
    {
        try
        {
            if (File.Exists(path) && JsonSerializer.Deserialize<CompanionData>(File.ReadAllText(path)) is { } c &&
                IsMount(c.Species) && c.Name is { Length: > 0 and <= MaxName })
                return c;
        }
        catch (Exception e) when (e is IOException or JsonException) { }
        return null;
    }

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this));

    /// <summary>Libérer le compagnon. Son souvenir reste dans le profil.</summary>
    public static void Release(string path)
    {
        if (Load(path) is not { } c) return;
        File.AppendAllText(path + ".souvenirs", $"{c.Name} ({Creatures.Get(c.Species).Name})\n");
        File.Delete(path);
    }
}

/// <summary>L'adieu : il regarde son veilleur une dernière fois, puis s'en retourne à la nature.</summary>
public sealed class Farewell
{
    public const double Look = 3, Duration = 9;
    private readonly float _away;

    public Creature Body { get; }
    public double Elapsed { get; private set; }
    public bool Done => Elapsed >= Duration;

    public Farewell(Species species, double x, double y, double z, double playerX, double playerZ)
    {
        var toward = (float)Math.Atan2(-(playerX - x), -(playerZ - z));
        _away = toward + MathF.PI;
        Body = new Creature { Id = -2, Species = species, X = x, Y = y, Z = z, Yaw = toward, Anim = Anim.Curieux };
    }

    public void Update(World world, double dt)
    {
        if (Done || dt <= 0) return;
        dt = Math.Min(dt, 0.1);
        Elapsed += dt;
        if (Elapsed < Look)
        {
            Body.Anim = Elapsed < Look - 1 ? Anim.Curieux : Anim.Repos;
            return;
        }

        // Demi-tour en douceur, puis il prend de la vitesse.
        var turn = MathF.IEEERemainder(_away - Body.Yaw, MathF.Tau);
        Body.Yaw += Math.Clamp(turn, (float)(-4 * dt), (float)(4 * dt));
        var gone = Elapsed - Look;
        var model = Creatures.Get(Body.Species);
        var speed = (model.Walk + (model.Run - model.Walk) * Math.Clamp(gone - 1.5, 0, 1)) * dt;
        double dx = -Math.Sin(Body.Yaw) * speed, dz = -Math.Cos(Body.Yaw) * speed;
        switch (Body.Species)
        {
            case var s when Saddles.Flies(s):
                Body.Anim = Anim.Vol;
                (Body.X, Body.Y, Body.Z) = (Body.X + dx, Body.Y + Math.Min(gone, 3) * 1.6 * dt, Body.Z + dz);
                break;
            case var s when Saddles.Swims(s):
                // Elle plonge tant qu'il y a de l'eau sous elle.
                Body.Anim = Anim.Marche;
                Body.X += dx;
                Body.Z += dz;
                if (Blocks.IsWater(world.Peek(new BlockPos((int)Math.Floor(Body.X), (int)Math.Floor(Body.Y - 0.5), (int)Math.Floor(Body.Z)))))
                    Body.Y -= 0.8 * dt;
                break;
            default:
                Body.Anim = gone < 2 ? Anim.Marche : Anim.Fuite;
                if (!Wildlife.Step(world, Body, dx, dz, climb: Body.Species == Species.Drake ? 6 : 2))
                    Body.Yaw += (float)(5 * dt);
                break;
        }
    }
}

/// <summary>L'épreuve du lien : garder l'équilibre quelques secondes pendant que la bête se débat.</summary>
public sealed class Trial(Random random)
{
    public const double Duration = 7;
    private double _push, _nextPush;

    /// <summary>De -1 à 1 ; au-delà, on tombe.</summary>
    public double Balance { get; private set; }
    public double Elapsed { get; private set; }
    public bool Won => Elapsed >= Duration && !Lost;
    public bool Lost { get; private set; }

    /// <param name="steer">-1 pour se pencher à gauche, 1 à droite, 0 sinon.</param>
    public void Update(double dt, double steer)
    {
        if (Won || Lost) return;
        Elapsed += dt;
        _nextPush -= dt;
        if (_nextPush <= 0)
        {
            _nextPush = 0.6 + random.NextDouble() * 0.7;
            _push = (random.Next(2) == 0 ? -1 : 1) * (0.45 + random.NextDouble() * 0.45);
        }
        // La secousse entraîne ; se pencher de l'autre côté compense.
        Balance += (_push + steer * 1.3 + Balance * 0.35) * dt;
        if (Math.Abs(Balance) >= 1) Lost = true;
    }
}

/// <summary>Le compagnon quand on ne le monte pas : il vit sa vie, et revient au sifflement.</summary>
public sealed class CompanionWalker(Random random)
{
    private double _timer, _coming, _homeX, _homeZ;

    public Creature Body { get; } = new() { Id = -1, Species = Species.Drake };
    public bool Present { get; private set; }
    public bool Coming { get; private set; }

    public void Leave(Species species, double x, double y, double z, float yaw)
    {
        Body.Species = species;
        (Body.X, Body.Y, Body.Z, Body.Yaw) = (x, y, z, yaw);
        (_homeX, _homeZ, Present, Coming, _timer) = (x, z, true, false, 3);
    }

    public void Hide() => Present = false;

    /// <summary>Vient de réapparaître au loin : il faut encore le poser sur le sol.</summary>
    private bool _land;
    private double _checked;

    /// <summary>Cherche autour du joueur une colonne où le compagnon tient debout, et l'y pose.</summary>
    private void Land(World world, double px, double py, double pz)
    {
        _land = false;
        if (Colossi.Tramples(Body.Species))
        {
            // Un colosse a besoin de place : la plus proche, à une douzaine de blocs.
            var side = Math.Atan2(Body.Z - pz, Body.X - px);
            if (Wildlife.RoomNear(world, Body.Species, px + Math.Cos(side) * 14, py, pz + Math.Sin(side) * 14) is { } spot)
                (Body.X, Body.Y, Body.Z) = spot;
            return;
        }
        var from = Math.Atan2(Body.Z - pz, Body.X - px);
        for (var turn = 0; turn < 8; turn++)
        for (var reach = 30; reach >= 10; reach -= 10)
        {
            var angle = from + turn * Math.PI / 4;
            double x = px + Math.Cos(angle) * reach, z = pz + Math.Sin(angle) * reach;
            int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z);
            for (var y = (int)py + 8; y >= (int)py - 8; y--)
            {
                if (world.Peek(new BlockPos(bx, y - 1, bz)) is not { } under || !Blocks.IsSolid(under)) continue;
                if (world.Peek(new BlockPos(bx, y, bz)) is not { } a || Blocks.IsSolid(a) || Blocks.IsWater(a) || Fluids.IsLava(a)) continue;
                if (world.Peek(new BlockPos(bx, y + 1, bz)) is not { } b || Blocks.IsSolid(b)) continue;
                (Body.X, Body.Y, Body.Z) = (x, y, z);
                return;
            }
        }
    }

    /// <summary>Siffle : de loin, il réapparaît à une trentaine de blocs et on le voit arriver.</summary>
    public void Whistle(Species species, double px, double py, double pz)
    {
        var dx = Body.X - px;
        var dz = Body.Z - pz;
        var distance = Math.Sqrt(dx * dx + dz * dz);
        if (!Present || distance > 40 || Body.Species != species)
        {
            var angle = !Present || distance < 1 ? random.NextDouble() * Math.Tau : Math.Atan2(dz, dx);
            Body.Species = species;
            (Body.X, Body.Y, Body.Z) = (px + Math.Cos(angle) * 30, py + (Saddles.Flies(species) ? 8 : 2), pz + Math.Sin(angle) * 30);
            _land = !Saddles.Flies(species) && !Saddles.Swims(species);
        }
        (Present, Coming, _coming) = (true, true, 0);
    }

    /// <summary>Renvoie un message quand il ne peut pas venir.</summary>
    public string? Update(World world, double px, double py, double pz, double dt)
    {
        if (!Present || dt <= 0) return null;
        dt = Math.Min(dt, 0.1);
        var flying = Saddles.Flies(Body.Species);
        var model = Creatures.Get(Body.Species);
        if (Saddles.Swims(Body.Species)) return Swim(world, px, py, pz, dt);
        if (Coming && _land) Land(world, px, py, pz);
        // Pris dans un mur ou un recoin, il s'en dégage.
        if (!flying && (_checked -= dt) <= 0)
        {
            _checked = 2;
            Wildlife.Unstick(world, Body);
        }
        if (Coming)
        {
            _coming += dt;
            double dx = px - Body.X, dy = py - Body.Y, dz = pz - Body.Z, flat = Math.Sqrt(dx * dx + dz * dz);
            var colossus = Colossi.Tramples(Body.Species);
            var girth = colossus ? Wildlife.Girth(Body.Species) : 0;
            if (flat < 2.6 + girth && Math.Abs(dy) < (colossus ? 5 : 2.5))
            {
                (Coming, _homeX, _homeZ, _timer, Body.Anim) = (false, Body.X, Body.Z, 6, Anim.Curieux);
                return null;
            }
            Body.Yaw = (float)Math.Atan2(-dx, -dz);
            // La tortue-montagne presse le pas quand on l'appelle.
            var speed = (colossus ? 3.5 : model.Run) * dt;
            if (flying)
            {
                // En vol, droit vers le joueur, un peu au-dessus tant qu'il est loin.
                var up = dy + Math.Min(6, flat * 0.3);
                var length = Math.Max(0.01, Math.Sqrt(flat * flat + up * up));
                Body.X += dx / length * speed;
                Body.Y += up / length * speed;
                Body.Z += dz / length * speed;
                Body.Anim = Anim.Vol;
            }
            else
            {
                Body.Anim = Anim.Fuite;
                if (!Wildlife.Step(world, Body, dx / flat * speed, dz / flat * speed, climb: Body.Species == Species.Drake ? 6 : 2) || _coming > (colossus ? 20 : 8))
                {
                    Coming = false;
                    Body.Anim = Anim.Repos;
                    _timer = 4;
                    return "Ton compagnon ne peut pas venir jusqu'à toi d'ici.";
                }
            }
            return null;
        }

        _timer -= dt;
        if (_timer <= 0)
        {
            Body.Anim = random.Next(4) switch { 0 => Anim.Marche, 1 => Anim.Sommeil, 2 => Anim.Curieux, _ => Anim.Repos };
            _timer = Body.Anim == Anim.Sommeil ? 12 : 2 + random.NextDouble() * 4;
            if (Body.Anim == Anim.Marche)
            {
                var back = (Body.X - _homeX) * (Body.X - _homeX) + (Body.Z - _homeZ) * (Body.Z - _homeZ) > 36;
                Body.Yaw = back
                    ? (float)Math.Atan2(-(_homeX - Body.X), -(_homeZ - Body.Z))
                    : random.NextSingle() * MathF.Tau;
            }
        }
        // Une fée-dragon restée en l'air redescend se poser.
        if (flying && world.Peek(new BlockPos((int)Math.Floor(Body.X), (int)Math.Floor(Body.Y - 0.05), (int)Math.Floor(Body.Z))) is { } below &&
            !Blocks.IsSolid(below) && !Blocks.IsWater(below))
        {
            Body.Y -= 3 * dt;
            Body.Anim = Anim.Vol;
        }
        else if (Body.Anim == Anim.Vol) Body.Anim = Anim.Repos;
        else if (Body.Anim == Anim.Marche)
        {
            var speed = model.Walk * dt;
            if (!Wildlife.Step(world, Body, -Math.Sin(Body.Yaw) * speed, -Math.Cos(Body.Yaw) * speed)) Body.Yaw += 2;
        }
        return null;
    }

    /// <summary>De l'eau assez profonde près d'un endroit, au plus près d'abord.</summary>
    public static (double X, double Y, double Z)? WaterNear(World world, double px, double py, double pz)
    {
        int x = (int)Math.Floor(px), y = (int)Math.Floor(py), z = (int)Math.Floor(pz);
        for (var r = 0; r <= 10; r++)
        for (var dz = -r; dz <= r; dz++)
        for (var dx = -r; dx <= r; dx++)
        {
            if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
            for (var dy = 1; dy >= -8; dy--)
                if (Blocks.IsWater(world.Peek(new BlockPos(x + dx, y + dy, z + dz))) &&
                    Blocks.IsWater(world.Peek(new BlockPos(x + dx, y + dy - 1, z + dz))))
                    return (x + dx + 0.5, y + dy - 1, z + dz + 0.5);
        }
        return null;
    }

    /// <summary>L'orque ne quitte pas l'eau : au sifflet, elle vient au point d'eau le plus proche.</summary>
    private string? Swim(World world, double px, double py, double pz, double dt)
    {
        if (!Coming)
        {
            Body.Anim = Anim.Repos;
            return null;
        }
        if (WaterNear(world, px, py, pz) is not { } spot)
        {
            (Coming, Present) = (false, false);
            return "Ton dragon des lagons reste dans l'eau : siffle près d'un rivage.";
        }
        double dx = spot.X - Body.X, dy = spot.Y - Body.Y, dz = spot.Z - Body.Z;
        var length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        var speed = Creatures.Get(Body.Species).Run * dt;
        if (length <= speed)
        {
            (Body.X, Body.Y, Body.Z, Coming, Body.Anim) = (spot.X, spot.Y, spot.Z, false, Anim.Curieux);
            return null;
        }
        Body.Yaw = (float)Math.Atan2(-dx, -dz);
        Body.Anim = Anim.Fuite;
        (double X, double Y, double Z) next = (Body.X + dx / length * speed, Body.Y + dy / length * speed, Body.Z + dz / length * speed);
        // Venue de loin ou bloquée par la terre : elle surgit près du rivage.
        if (world.Peek(new BlockPos((int)Math.Floor(next.X), (int)Math.Floor(next.Y + 0.5), (int)Math.Floor(next.Z))) is var ahead && !Blocks.IsWater(ahead) && length > 12)
            next = (spot.X - dx / length * 10, spot.Y, spot.Z - dz / length * 10);
        (Body.X, Body.Y, Body.Z) = next;
        return null;
    }
}
