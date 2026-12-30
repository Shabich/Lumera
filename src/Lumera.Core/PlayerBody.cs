namespace Lumera.Core;

/// <param name="Climb">Monture volante ou nageuse : la part du mouvement qui monte (+) ou descend (−), selon le regard.</param>
public readonly record struct MoveInput(float X, float Z, bool Jump, bool Sprint, bool Down, float Climb = 0);

/// <summary>Déplacement et collisions d'un joueur contre les blocs. La position est celle des pieds.</summary>
public sealed class PlayerBody
{
    public const double HalfWidth = 0.3, BodyHeight = 1.8, EyeHeight = 1.62;

    public double X, Y, Z;
    public double VelocityY;
    private bool _placed;
    public bool OnGround { get; private set; }
    public bool Flying;

    private bool _dropping;
    private bool _cradled;

    /// <summary>Une chute involontaire, déjà rapide, avec encore du vide dessous : une fée-dragon peut intervenir.</summary>
    public bool NeedsCatch(Func<BlockPos, Block?> blockAt)
    {
        if (Flying || Mount is not null || Weightless || _dropping || _cradled || OnGround || VelocityY > -20) return false;
        int x = (int)Math.Floor(X), z = (int)Math.Floor(Z);
        for (var y = (int)Math.Floor(Y) - 1; y >= (int)Math.Floor(Y) - 6 && y >= 0; y--)
            if (blockAt(new BlockPos(x, y, z)) is not { } b || Blocks.IsSolid(b) || Blocks.IsWater(b)) return false;
        return true;
    }

    /// <summary>Retenu par une fée-dragon sauvage : on descend doucement jusqu'au sol.</summary>
    public void Cradle()
    {
        _cradled = true;
        VelocityY = -6;
    }

    /// <summary>Deux fois Espace : s'envoler, ou se laisser tomber. Cette chute-là ne fait pas mal.</summary>
    public void ToggleFlight()
    {
        Flying = !Flying;
        _dropping = !Flying;
        VelocityY = 0;
    }
    /// <summary>La monture, ou null à pied.</summary>
    public Species? Mount;
    /// <summary>Force du lien avec la monture, de 1 à 5 : elle va un peu plus vite à mesure qu'il grandit.</summary>
    public int Bond = 1;
    /// <summary>Don d'Apesanteur : sauts hauts, chute lente et sans mal.</summary>
    public bool Weightless;
    private (double X, double Y, double Z)? _hook;
    private double _hooked;
    public bool Hooked => _hook is not null;
    /// <summary>Après un voyage instantané : plus de grappin qui tire, ni d'élan.</summary>
    public void Unhook()
    {
        _hook = null;
        _cradled = _dropping = _sailed = false;
        VelocityY = 0;
    }

    /// <summary>Le grappin a accroché : on est tiré jusqu'à ce point, et la suite de la chute est sans mal.</summary>
    public void Hook(double x, double y, double z) => (_hook, _hooked, _dropping) = ((x, y, z), 0, true);
    /// <summary>Rang de la meilleure cape du sac (0 : aucune).</summary>
    public int Cape;
    /// <summary>« Grande voile » et « Pas du vent », niveaux 0 à 3.</summary>
    public int Sail, Leap;
    private static readonly double[] Jumps = [8.6, 10.2, 11.5, 12.6];
    /// <summary>On a plané avec la Grande voile depuis le dernier appui : l'atterrissage sera sans mal.</summary>
    private bool _sailed;
    public double GlideTime => Gear.GlideTime(Cape) * (1 + 0.5 * Sail);
    public bool Gliding { get; private set; }
    /// <summary>Secondes déjà planées depuis le dernier appui (sol, eau ou monture).</summary>
    private double _glided;
    /// <summary>Ce qui reste du vol plané de la cape, de 1 (plein) à 0 (épuisé).</summary>
    public double GlideLeft => Cape == 0 ? 1 : Math.Max(0, 1 - _glided / GlideTime);
    public bool Climbing { get; private set; }
    /// <summary>Rang des meilleures bottes du sac (0 : aucune).</summary>
    public int Boots;
    /// <summary>En créatif : on court sans jamais se fatiguer.</summary>
    public bool Tireless;
    /// <summary>Ce qui reste d'endurance pour courir à pied, de 1 (plein) à 0 (épuisé).</summary>
    public double Stamina { get; private set; } = 1;
    /// <summary>Vrai quand on court à pied en ce moment.</summary>
    public bool Running { get; private set; }
    private bool _winded;
    /// <summary>Vitesse de chute au dernier atterrissage de cette image (0 sinon).</summary>
    public double LandingSpeed { get; private set; }

    private double _held = 1;

    /// <summary>Retenu par un monstre : la vitesse baisse, puis revient d'elle-même.</summary>
    public void Hamper(double factor) => _held = Math.Min(_held, factor);

    /// <summary>Poussé ou aspiré, sans traverser les murs.</summary>
    public void Shove(Func<BlockPos, Block?> blockAt, double dx, double dz)
    {
        if (Carried is not null) Carried(dx, dz);
        else Slide(blockAt, dx, dz);
    }

    /// <summary>À bord d'un navire : les poussées se calculent dans son repère (posé par <see cref="ShipDeck"/>).</summary>
    internal Action<double, double>? Carried;

    internal void Slide(Func<BlockPos, Block?> blockAt, double dx, double dz)
    {
        Move(blockAt, 0, dx);
        Move(blockAt, 2, dz);
    }

    /// <summary>Repoussé par un grand animal, sans jamais entrer dans un bloc.</summary>
    internal void Nudge(Func<BlockPos, Block?> blockAt, double dx, double dy, double dz)
    {
        Move(blockAt, 0, dx);
        Move(blockAt, 1, dy);
        Move(blockAt, 2, dz);
    }

    /// <summary>Soulevé du sol.</summary>
    public void Toss(double speed)
    {
        if (OnGround) (VelocityY, OnGround) = (speed, false);
    }

    /// <summary>Une plante-mâchoire est-elle à portée de morsure ?</summary>
    public bool Bitten(Func<BlockPos, Block?> blockAt) => Bitten(blockAt, out _);

    /// <summary>Et laquelle, pour savoir d'où vient la morsure.</summary>
    public bool Bitten(Func<BlockPos, Block?> blockAt, out BlockPos plant)
    {
        plant = default;
        const double Reach = SnapPlant.Reach;
        for (var y = (int)Math.Floor(Y) - 2; y <= (int)Math.Floor(Y) + 1; y++)
        for (var z = (int)Math.Floor(Z - Reach); z <= (int)Math.Floor(Z + Reach); z++)
        for (var x = (int)Math.Floor(X - Reach); x <= (int)Math.Floor(X + Reach); x++)
        {
            if (blockAt(new BlockPos(x, y, z)) != Block.PlanteMachoire) continue;
            double dx = x + 0.5 - X, dz = z + 0.5 - Z;
            if (dx * dx + dz * dz >= Reach * Reach || Y >= y + 2.3 || Y <= y - 1) continue;
            // Les têtes ne traversent pas un mur.
            var between = new BlockPos((int)Math.Floor(X + dx / 2), (int)Math.Floor(Y + 1), (int)Math.Floor(Z + dz / 2));
            if (blockAt(between) is { } wall && Blocks.Get(wall).Solid) continue;
            plant = new BlockPos(x, y, z);
            return true;
        }
        return false;
    }

    /// <summary>De combien monter pour passer le bord devant soi (moins de deux blocs), ou null s'il est trop haut.</summary>
    private double? Ledge(Func<BlockPos, Block?> blockAt, double dirX, double dirZ)
    {
        var (x, y, z) = (X, Y, Z);
        double? found = null;
        for (var rise = 0.25; rise <= 1.8 && found is null; rise += 0.25)
        {
            (X, Y, Z) = (x, y + rise, z);
            if (Collides(blockAt)) break; // un plafond au-dessus de la tête
            (X, Z) = (x + dirX * 0.4, z + dirZ * 0.4);
            if (!Collides(blockAt)) found = rise;
        }
        (X, Y, Z) = (x, y, z);
        return found;
    }

    /// <summary>Posé sur un sol qui n'est pas fait de blocs (le dos d'une baleine).</summary>
    public void Land(double y)
    {
        (Y, VelocityY, OnGround) = (y, 0, true);
        _dropping = _cradled = _sailed = false;
    }

    /// <summary>La monture volante a pied : elle s'est posée et marche.</summary>
    public bool MountWalking { get; private set; }

    /// <summary>
    /// Une monture ailée se pose dès qu'elle touche terre et marche ; elle redécolle avec Espace,
    /// en visant franchement le ciel, ou quand le sol se dérobe sous elle.
    /// </summary>
    private void Footing(Func<BlockPos, Block?> blockAt, MoveInput input, bool winged)
    {
        bool Ground(double below) => blockAt(new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y - below), (int)Math.Floor(Z))) is { } b && Blocks.IsSolid(b);
        if (!winged || input.Jump || input.Climb > 0.3f) MountWalking = false;
        else if (!MountWalking) MountWalking = VelocityY <= 0 && (OnGround || Ground(0.35));
        else if (!OnGround && !Ground(0.5) && !Ground(1.5) && !Ground(2.5)) MountWalking = false;
    }

    /// <summary>X et Z de l'entrée sont la direction voulue dans le monde.</summary>
    public void Step(Func<BlockPos, Block?> blockAt, MoveInput input, double dt)
    {
        dt = Math.Min(dt, 0.05);
        LandingSpeed = 0;
        // Sur un chunk pas encore chargé, on attend au lieu de tomber dans le vide.
        if (blockAt(new BlockPos((int)Math.Floor(X), 0, (int)Math.Floor(Z))) is null) return;

        // À la première image : si le terrain a changé depuis la sauvegarde, on remonte à l'air libre.
        if (!_placed)
        {
            _placed = true;
            while (Y < WorldConst.Height && Collides(blockAt)) Y = Math.Floor(Y) + 1;
        }

        var here = blockAt(new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y + 0.6), (int)Math.Floor(Z)));
        // Une eau peu profonde ne porte pas.
        var inWater = Y + 0.6 - Math.Floor(Y + 0.6) < Fluids.Height(here);
        // En selle, c'est la bête qui décide : le vol libre du cavalier s'arrête.
        if (Mount is not null) Flying = false;
        var winged = Saddles.Flies(Mount);
        Footing(blockAt, input, winged && !inWater);
        var flying = Flying || (winged && !MountWalking);
        if (_hook is { } to)
        {
            // Sauter ou se baisser lâche la liane ; une mauvaise prise aussi, au bout de trois secondes.
            double hx = to.X - X, hy = to.Y - Y, hz = to.Z - Z, far = Math.Sqrt(hx * hx + hy * hy + hz * hz);
            if (!flying && Mount is null && far > 0.8 && (_hooked += dt) < 3 && !(_hooked > 0.2 && (input.Jump || input.Down)))
            {
                var pull = Math.Min(24 * dt, far) / far;
                double bx = X, by = Y, bz = Z;
                Move(blockAt, 1, hy * pull);
                Move(blockAt, 0, hx * pull);
                Move(blockAt, 2, hz * pull);
                VelocityY = 0;
                OnGround = false;
                if (Math.Abs(X - bx) + Math.Abs(Y - by) + Math.Abs(Z - bz) > 0.01) return;
            }
            _hook = null;
            VelocityY = 5;
        }
        var drake = Mount == Species.Drake;
        // Les montures à pied sont plus rapides que la marche.
        // Ce qui nous retient lâche peu à peu.
        var held = _held;
        _held = Math.Min(1, _held + dt * 2);
        var speed = winged && !MountWalking ? 12.0 : Flying ? 11.0 : inWater ? 3.0 : drake ? 8.0 : Mount is null ? 4.3 : 7.0;
        var swimmer = Saddles.Swims(Mount);
        if (swimmer) speed = inWater ? 11 : 1.5;
        if (Mount == Species.Basilic) speed = inWater ? 3 : 6;
        // La tortue-montagne va son train, moins vite que la marche.
        var colossus = Colossi.Tramples(Mount);
        if (colossus) speed = inWater ? 2.5 : 3.2;
        if (Mount is not null) speed *= 1 + 0.06 * (Math.Clamp(Bond, 1, 5) - 1);
        double length = Math.Sqrt(input.X * input.X + input.Z * input.Z);
        // Seule la course à pied fatigue : ni en selle, ni en vol, ni en planant, ni à la nage.
        var afoot = Mount is null && !Flying && !inWater && !Gliding;
        // Un sentier tassé se parcourt plus vite.
        if (afoot && blockAt(new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y - 0.2), (int)Math.Floor(Z))) == Block.Sentier) speed *= 1.3;
        var tiring = afoot && !Tireless && input.Sprint && length > 0.1;
        Running = afoot && input.Sprint && length > 0.1 && !(tiring && _winded);
        Breathe(tiring && !_winded, length > 0.1, dt);
        // Essoufflé, on marche : la touche Courir n'accélère plus, sans aucun mal.
        if (input.Sprint && !(tiring && !Running)) speed *= Flying ? 2.0 : Saddles.Flies(Mount) ? 1.6 : 1.3;

        speed *= held;
        double scale = length > 1 ? speed / length : speed;

        if (flying)
            VelocityY = input.Jump ? speed * 0.7 : input.Down ? -speed * 0.7 : Saddles.Flies(Mount) ? speed * input.Climb : 0;
        else if (colossus && Covered(3))
            // Elle flotte, le dos hors de l'eau : on la sent remonter doucement.
            VelocityY = Math.Min(VelocityY + 12 * dt, 2.5);
        else if (colossus && Covered(2.5))
            VelocityY = 0;
        else if (swimmer && inWater)
            VelocityY = input.Jump ? 6 : input.Down ? -6 : speed * input.Climb;
        else if (inWater)
            VelocityY = input.Jump ? 3.2 : Math.Max(VelocityY - 8 * dt, -2.5);
        else
        {
            VelocityY = Math.Max(VelocityY - 28 * dt, -55);
            if (input.Jump && OnGround && !swimmer && !colossus) VelocityY = drake ? 11 : Weightless ? 14 : Mount is null ? Jumps[Leap] : Jumps[0];
            if (Weightless) VelocityY = Math.Max(VelocityY, -4);
            if (_cradled) VelocityY = Math.Max(VelocityY, -6);
        }
        bool Covered(double dy) =>
            blockAt(new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y + dy), (int)Math.Floor(Z))) is { } water && Blocks.IsWater(water);
        // Sur une liane : on monte, on descend, ou on glisse lentement.
        var liana = !flying && Mount is null && (Liana(0.2) || Liana(1.2));
        if (liana) VelocityY = input.Jump ? 4 : input.Down ? -4 : Math.Max(VelocityY, -1);
        // Sur un échafaudage, on tient en place tant qu'on ne monte ni ne descend.
        if (liana && !input.Jump && !input.Down && (Scaffold(0.2) || Scaffold(1.2))) VelocityY = 0;
        bool Scaffold(double dy) =>
            blockAt(new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y + dy), (int)Math.Floor(Z))) == Block.Echafaudage;
        bool Liana(double dy) =>
            blockAt(new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y + dy), (int)Math.Floor(Z))) is { } b &&
            (b == Block.Liane || Blocks.Get(b).Climbable);

        // Voiles du drake ou cape : on plane tant qu'on tient Espace, sans jamais remonter.
        // Le drake plane sans limite ; la cape, seulement un moment.
        var glide = Gear.GlideSpeed;
        Gliding = (drake || (Mount is null && _glided < GlideTime)) && !OnGround && !inWater && !liana && input.Jump && VelocityY < -glide;
        if (Gliding)
        {
            VelocityY = -glide;
            if (!drake) (_glided, _sailed) = (_glided + dt, _sailed || Sail > 0);
        }

        var grounded = OnGround && !flying;
        // Le courant entraîne doucement.
        if (!flying && Mount is null)
        {
            var current = Fluids.Current(blockAt, new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y + 0.1), (int)Math.Floor(Z)));
            if (current.X != 0) Walk(blockAt, 0, current.X * 1.2 * dt, grounded);
            if (current.Y != 0) Walk(blockAt, 2, current.Y * 1.2 * dt, grounded);
        }
        // Une monture prise dans un mur (on l'a fait pivoter dedans) finit toujours par s'en dégager.
        double fromX = X, fromZ = Z;
        var wall = Walk(blockAt, 0, input.X * scale * dt, grounded);
        wall |= Walk(blockAt, 2, input.Z * scale * dt, grounded);
        var held2 = Mount is not null && length > 0.1 && Math.Abs(X - fromX) + Math.Abs(Z - fromZ) < 0.001 && Bulk(blockAt) > 0;
        _pinned = held2 ? _pinned + dt : _squeezing > 0 ? _pinned : 0;
        if (_pinned > 1) (_pinned, _squeezing) = (0, 0.6);
        _squeezing = Math.Max(0, _squeezing - dt);
        // Pousser contre une paroi la fait grimper au drake, même à la verticale.
        Climbing = drake && wall && length > 0.1 && !input.Down;
        if (Climbing) VelocityY = 6.5;
        Climbing |= liana;
        // Sortir de l'eau : en poussant contre la berge avec Espace, on se hisse dessus.
        if (wall && !flying && input.Jump && length > 0.1 && Wet() && Ledge(blockAt, input.X / length, input.Z / length) is { } rise)
            VelocityY = Math.Sqrt(2 * 28 * (rise + 0.3));
        bool Wet() => inWater ||
            blockAt(new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y - 0.1), (int)Math.Floor(Z))) is { } under && Blocks.IsWater(under);
        OnGround = false;
        if (Move(blockAt, 1, VelocityY * dt))
        {
            OnGround = VelocityY < 0;
            // Une monture amortit la chute.
            if (OnGround && !inWater && Mount is null && !Weightless && !_dropping && !_cradled && !_sailed) LandingSpeed = -VelocityY;
            VelocityY = 0;
        }
        // Un plafond au ciel : au-delà, la liaison avec un ami serait refusée.
        if (Y > WorldConst.Height + 64) (Y, VelocityY) = (WorldConst.Height + 64, Math.Min(VelocityY, 0));
        if (OnGround || inWater || Flying) _dropping = _cradled = _sailed = false;
        // Le sol, l'eau ou une monture rendent tout le vol plané.
        if (OnGround || inWater || Flying || Mount is not null) _glided = 0;
    }

    /// <summary>Depuis combien de temps la monture pousse sans avancer, et pour combien de temps elle force le passage.</summary>
    private double _pinned, _squeezing;

    /// <summary>Descendre d'un colosse : à côté de lui, sur un sol libre, et non au milieu de son ventre.</summary>
    public void StepOff(Func<BlockPos, Block?> blockAt, double yaw, double reach)
    {
        var (x, y, z) = (X, Y, Z);
        foreach (var turn in (double[])[Math.PI / 2, -Math.PI / 2, Math.PI, 0])
        for (var up = 4; up >= -6; up--)
        {
            (X, Y, Z) = (x - Math.Sin(yaw + turn) * reach, Math.Floor(y) + up, z - Math.Cos(yaw + turn) * reach);
            if (blockAt(new BlockPos((int)Math.Floor(X), (int)Math.Floor(Y - 1), (int)Math.Floor(Z))) is { } floor &&
                Blocks.IsSolid(floor) && !Collides(blockAt))
            {
                VelocityY = 0;
                return;
            }
        }
        (X, Y, Z) = (x, y, z);
        MoveToSafety(blockAt, false);
    }

    /// <summary>L'endurance baisse quand on court, et revient sinon (plus vite à l'arrêt).</summary>
    private void Breathe(bool spending, bool moving, double dt)
    {
        if (Tireless) (Stamina, _winded) = (1, false);
        else if (spending)
        {
            Stamina = Math.Max(0, Stamina - dt / Gear.RunTime(Boots));
            _winded = Stamina <= 0;
        }
        else
        {
            Stamina = Math.Min(1, Stamina + dt / (moving ? Gear.RestWalking : Gear.RestStill));
            if (Stamina >= Gear.SecondWind) _winded = false;
        }
    }

    /// <summary>Avance ; au sol, monte tout seul une marche d'un demi-bloc.</summary>
    private bool Walk(Func<BlockPos, Block?> blockAt, int axis, double delta, bool grounded)
    {
        double x = X, y = Y, z = Z;
        if (!Move(blockAt, axis, delta)) return false;
        if (!grounded) return true;
        double blockedX = X, blockedZ = Z;
        // En selle, la bête enjambe d'elle-même une marche d'un bloc entier.
        var step = Mount is null ? 0.51 : Colossi.Tramples(Mount) ? 3.05 : 1.05;
        (X, Y, Z) = (x, y + step, z);
        if (!Collides(blockAt) && !Move(blockAt, axis, delta))
        {
            Move(blockAt, 1, -step); // redescend jusqu'à toucher la marche
            return false;
        }
        (X, Y, Z) = (blockedX, y, blockedZ);
        return true;
    }

    /// <summary>Avance sur un axe par petits pas ; renvoie vrai si un bloc arrête le mouvement.</summary>
    private bool Move(Func<BlockPos, Block?> blockAt, int axis, double delta)
    {
        var steps = (int)Math.Ceiling(Math.Abs(delta) / 0.4);
        for (var i = 0; i < steps; i++)
        {
            var part = delta / steps;
            ref var coord = ref axis == 0 ? ref X : ref axis == 1 ? ref Y : ref Z;
            var before = coord;
            var bulk = Bulk(blockAt);
            coord += part;
            // La monture, plus grosse que nous, ne s'enfonce pas davantage qu'elle ne l'est déjà.
            bool Stopped() => Collides(blockAt) || _squeezing <= 0 && Bulk(blockAt) > bulk;
            if (!Stopped()) continue;
            // Se rapproche de l'obstacle par moitiés successives.
            var free = 0.0;
            var blocked = part;
            for (var k = 0; k < 20; k++)
            {
                var middle = (free + blocked) / 2;
                coord = before + middle;
                if (Stopped()) blocked = middle;
                else free = middle;
            }
            coord = before + free;
            return true;
        }
        return false;
    }

    /// <summary>Vers où regarde la monture (lacet, en radians).</summary>
    public double Facing;

    /// <summary>
    /// Les volumes de la monture : devant, demi-largeur, bas et haut. Le corps du cavalier gère les pieds ;
    /// ceux-ci commencent au-dessus d'une marche. Les ailes, trop larges, passent à travers.
    /// </summary>
    private IEnumerable<(double Ahead, double Half, double Low, double High)> Shape()
    {
        if (Mount is not { } mount) yield break;
        if (mount == Species.FeeDragon)
        {
            yield return (0, 1.1, 1.1, 4.5);
            yield return (1.9, 0.7, 2.2, 4.8);
            yield return (3.3, 0.55, 2.8, 5.0); // la tête
            yield break;
        }
        var seat = Saddles.Height(mount);
        if (Colossi.Tramples(mount))
        {
            // La carapace commence au-dessus de ce que les pattes enjambent ; la tête dépasse devant.
            yield return (0, 5.2, 3.05, Colossi.ShellHeight + 1.5);
            yield return (7.5, 1.6, 3.6, 6.3);
            yield break;
        }
        yield return (0, 0.75, 1.1, seat + 1.4);
        yield return (1.4, 0.45, 1.1, seat + 0.8);
    }

    /// <summary>Combien de blocs pleins la monture traverse.</summary>
    private int Bulk(Func<BlockPos, Block?> blockAt)
    {
        var count = 0;
        foreach (var (ahead, half, low, high) in Shape())
        {
            double cx = X - Math.Sin(Facing) * ahead, cz = Z - Math.Cos(Facing) * ahead;
            for (var y = (int)Math.Floor(Y + low); y <= (int)Math.Floor(Y + high); y++)
            for (var z = (int)Math.Floor(cz - half); z <= (int)Math.Floor(cz + half); z++)
            for (var x = (int)Math.Floor(cx - half); x <= (int)Math.Floor(cx + half); x++)
                if (blockAt(new BlockPos(x, y, z)) is { } b && Colossi.Stops(blockAt, new BlockPos(x, y, z), b, Colossi.Tramples(Mount))) count++;
        }
        return count;
    }

    private bool Collides(Func<BlockPos, Block?> blockAt)
    {
        for (var y = (int)Math.Floor(Y); y <= (int)Math.Floor(Y + BodyHeight); y++)
        for (var z = (int)Math.Floor(Z - HalfWidth); z <= (int)Math.Floor(Z + HalfWidth); z++)
        for (var x = (int)Math.Floor(X - HalfWidth); x <= (int)Math.Floor(X + HalfWidth); x++)
        {
            if (blockAt(new BlockPos(x, y, z)) is not { } b || !Colossi.Stops(blockAt, new BlockPos(x, y, z), b, Colossi.Tramples(Mount))) continue;
            foreach (var box in Blocks.BoxesAt(b, (dx, dz) => blockAt(new BlockPos(x + dx, y, z + dz)) ?? Block.Air))
                if (x + box.X1 > X - HalfWidth && x + box.X0 < X + HalfWidth &&
                    y + box.Y1 > Y && y + box.Y0 < Y + BodyHeight &&
                    z + box.Z1 > Z - HalfWidth && z + box.Z0 < Z + HalfWidth)
                    return true;
        }
        return false;
    }

    /// <summary>
    /// Après le remplacement d'un chunk : sort le joueur d'un mur, ou le repose au sol
    /// si le sol qu'il foulait a disparu.
    /// </summary>
    public void MoveToSafety(Func<BlockPos, Block?> blockAt, bool wasOnGround)
    {
        if (Collides(blockAt))
        {
            Y = Math.Floor(Y);
            while (Y < WorldConst.Height && Collides(blockAt)) Y++;
            VelocityY = 0;
            return;
        }
        if (!wasOnGround || Flying) return;
        int x = (int)Math.Floor(X), z = (int)Math.Floor(Z);
        bool Ground(int y) => blockAt(new BlockPos(x, y, z)) is { } b && Blocks.IsSolid(b);
        var feet = (int)Math.Floor(Y);
        for (var y = feet - 1; y >= feet - 4; y--)
            if (Ground(y)) return;
        // Plus rien sous les pieds : on remonte au sol le plus haut de la colonne.
        for (var y = WorldConst.Height - 1; y > 0; y--)
        {
            if (!Ground(y)) continue;
            Y = y + 1;
            VelocityY = 0;
            return;
        }
    }

    /// <summary>Vrai si un bloc posé à cet endroit enfermerait le joueur.</summary>
    public bool Overlaps(BlockPos p) =>
        p.X + 1 > X - HalfWidth && p.X < X + HalfWidth &&
        p.Y + 1 > Y && p.Y < Y + BodyHeight &&
        p.Z + 1 > Z - HalfWidth && p.Z < Z + HalfWidth;
}
