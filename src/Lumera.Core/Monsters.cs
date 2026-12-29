namespace Lumera.Core;

/// <summary>
/// Un monstre : à quelle distance il te repère, sa portée, ses dégâts par seconde, combien de coups
/// il encaisse, ce qu'il laisse, et s'il ne chasse que la nuit.
/// </summary>
public sealed record Menace(double Sight, double Reach, double Damage, int Health, int Drop, int Count, bool NightOnly = false);

/// <summary>Les créatures qui attaquent. Toutes les autres sont pacifiques.</summary>
public sealed partial class Wildlife
{
    public static readonly IReadOnlyDictionary<Species, Menace> Monsters = new Dictionary<Species, Menace>
    {
        // Les ombres des profondeurs ont leur propre comportement (Prowl).
        [Species.Rodeur] = new(16, 1.4, 2.5, 4, (int)Block.Cristal, 1),
        [Species.Colosse] = new(16, 2.6, 4.5, 14, (int)Block.Cristal, 6),
        // Grottes.
        [Species.ChauveSouris] = new(10, 1.3, 0.8, 2, Items.Duvet, 1),
        [Species.AraigneeTisseuse] = new(12, 1.6, 1.8, 4, Items.Duvet, 2),
        // Canyons.
        [Species.ScorpionAmbre] = new(12, 1.6, 2, 5, (int)Block.AmbreBraise, 1),
        [Species.VerSables] = new(9, 2, 3, 7, (int)Block.AmbreBraise, 2),
        // Chasseurs de nuit.
        [Species.LoupGivre] = new(16, 1.6, 2, 4, (int)Block.Cristal, 1, NightOnly: true),
        [Species.PanthereLiane] = new(16, 1.7, 2.8, 6, Items.Duvet, 2, NightOnly: true),
        // Ne s'en prend qu'à qui vient trop près.
        [Species.GorilleMousse] = new(6, 2, 4, 12, (int)Block.Lunargent, 2),
        [Species.HomardForteresse] = new(5, 2, 3, 10, (int)Block.Coquillage, 3),
        // La mer : seulement si tu es dans l'eau.
        [Species.MureneRuban] = new(11, 1.6, 2, 4, Items.Poisson, 1),
        [Species.PoissonAbysses] = new(11, 1.6, 2, 3, (int)Block.Lunargent, 1),
    };

    public static bool IsMonster(Species s) => Monsters.ContainsKey(s);

    /// <summary>Un coup donné avec l'objet tenu : un nombre négatif à part des autres gestes.</summary>
    public static int Strike(int held) => -1000 - held;

    private Interaction Fight(Creature c, int held)
    {
        var name = Creatures.Get(c.Species).Name;
        if (!Monsters.TryGetValue(c.Species, out var menace)) return new(false, 0, 0, $"{name} ne te veut aucun mal.");
        // Un outil compte double.
        c.Wounds += held is >= Items.PiocheBois and <= Items.HachePierre ? 2 : 1;
        if (c.Wounds < menace.Health) return new(false, 0, 0, $"{name} encaisse le coup.");
        _creatures.Remove(c);
        return new(false, menace.Drop, menace.Count, $"{name} est vaincu.");
    }

    /// <summary>Un monstre qui a repéré quelqu'un s'approche et attaque ; faux s'il vaque à ses affaires.</summary>
    private bool Stalk(World world, Creature c, Habitat home, IReadOnlyList<Presence> players, bool night, double dt)
    {
        if (!Monsters.TryGetValue(c.Species, out var menace)) return false;
        if (world.Generator.Options.Mode == GameMode.Creatif || menace.NightOnly && !night) return false;
        var prey = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, prey));
        if (distance > menace.Sight) return false;
        // Ce qu'il aime, tenu en main, le calme ; la lumière d'une lanterne tient les monstres à distance.
        if (Gifts.TryGetValue(c.Species, out var gift) && gift.Want != 0 && prey.Held == gift.Want) return false;
        if (home.Land != Land.Cave && NearLight(world, prey.X, prey.Y, prey.Z)) return false;
        var sea = home.Way is Motion.Swim or Motion.Seabed;
        if (sea && !Water(world, prey.X, prey.Y + 0.4, prey.Z)) return false;

        c.Yaw = (float)Math.Atan2(-(prey.X - c.X), -(prey.Z - c.Z));
        var flat = Math.Sqrt((prey.X - c.X) * (prey.X - c.X) + (prey.Z - c.Z) * (prey.Z - c.Z));
        if (flat <= menace.Reach - 0.2 && Math.Abs(prey.Y - c.Y) < 1.8)
        {
            c.Anim = Anim.Curieux;
            return true;
        }
        c.Anim = home.Way == Motion.Fly ? Anim.Vol : Anim.Marche;
        var step = Math.Min(flat, Creatures.Get(c.Species).Run * 0.75 * dt);
        double dx = -Math.Sin(c.Yaw) * step, dz = -Math.Cos(c.Yaw) * step;
        var climb = Math.Clamp(prey.Y + 0.2 - c.Y, -3 * dt, 3 * dt);
        switch (home.Way)
        {
            case Motion.Walk:
                Step(world, c, dx, dz);
                break;
            case Motion.Seabed:
                var bed = world.Generator.HeightAt((int)Math.Floor(c.X + dx), (int)Math.Floor(c.Z + dz));
                if (Math.Abs(bed + 1 - c.Y) <= 1.5 && Water(world, c.X + dx, bed + 1.5, c.Z + dz)) (c.X, c.Y, c.Z) = (c.X + dx, bed + 1, c.Z + dz);
                break;
            default:
                var clear = sea ? Water(world, c.X + dx, c.Y + climb, c.Z + dz) : world.Peek(Cell(c.X + dx, c.Y + climb, c.Z + dz)) == Block.Air;
                if (clear) (c.X, c.Y, c.Z, c.AnchorY) = (c.X + dx, c.Y + climb, c.Z + dz, c.Y + climb);
                break;
        }
        return true;
    }
}
