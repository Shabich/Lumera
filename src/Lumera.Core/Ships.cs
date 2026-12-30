namespace Lumera.Core;

public enum ShipKind { Marchand, Peche, Pirate }

/// <summary>Où se trouve un navire à un instant : le milieu de la case centrale et son cap (radians, 0 = vers +X).</summary>
public readonly record struct ShipPose(double X, double Z, double Heading)
{
    // Dans le repère du navire, U va vers la proue et V vers le côté ; la case centrale couvre [0, 1[.
    public (double X, double Z) World(double u, double v)
    {
        var (dx, dz) = Turn(u - 0.5, v - 0.5);
        return (X + dx, Z + dz);
    }

    public (double U, double V) Local(double x, double z)
    {
        var (du, dv) = Unturn(x - X, z - Z);
        return (du + 0.5, dv + 0.5);
    }

    /// <summary>Une direction du navire vue dans le monde.</summary>
    public (double X, double Z) Turn(double u, double v)
    {
        double c = Math.Cos(Heading), s = Math.Sin(Heading);
        return (u * c - v * s, u * s + v * c);
    }

    /// <summary>Une direction du monde vue depuis le navire.</summary>
    public (double U, double V) Unturn(double x, double z)
    {
        double c = Math.Cos(Heading), s = Math.Sin(Heading);
        return (x * c + z * s, z * c - x * s);
    }

    /// <summary>L'orientation d'une créature (0 = vers -Z), passée du repère du navire à celui du monde.</summary>
    public float WorldYaw(float yaw) => (float)(yaw - Heading);
}

/// <summary>
/// Un navire qui vogue : il fait le tour d'une boucle en pleine mer, autour de (X, Z).
/// Sa place ne dépend que de la graine et du temps de navigation : l'hôte et les invités voient la même.
/// Le pont est à SeaLevel + 2.
/// </summary>
public sealed record Ship(ShipKind Kind, int X, int Z, uint Seed, int RouteX, int RouteZ)
{
    public const int Deck = WorldConst.SeaLevel + 2;

    public int Half => Kind == ShipKind.Peche ? 8 : 13;
    public int Beam => Kind == ShipKind.Peche ? 3 : 5;

    /// <summary>Blocs par seconde.</summary>
    public double Speed => Kind == ShipKind.Peche ? 1.2 : 1.8;

    public ShipPose PoseAt(double seconds)
    {
        var way = (Seed >> 30 & 1) == 0 ? 1 : -1;
        var t = Seed % 6283 / 1000.0 + way * seconds * Speed / ((RouteX + RouteZ) / 2.0);
        var (s, c) = Math.SinCos(t);
        return new(X + 0.5 + RouteX * c, Z + 0.5 + RouteZ * s, Math.Atan2(way * RouteZ * c, -way * RouteX * s));
    }

    /// <summary>Ce point du navire est-il à bord, ou tout contre la coque ?</summary>
    public bool Near(double u, double v, double y) =>
        u > -Half - 3 && u < Half + 8 && v > -Beam - 3 && v < Beam + 4 && y > Deck - 8 && y < Deck + 24;

    /// <summary>Le coffre des pirates, dans le repère du navire.</summary>
    public (int U, int Y, int V) Cabin => (-Half + 2, Deck + 1, -1);

    /// <summary>Le contenu de ce coffre est gardé au fond de la mer, sous le centre de la boucle.</summary>
    public BlockPos Strongbox => new(X, 1, Z);

    /// <summary>Qui vit à bord (places dans le repère du navire). Les pirates sont des monstres, placés à part.</summary>
    public IReadOnlyList<Nest> Crew => Kind switch
    {
        ShipKind.Marchand => [new(-4, Deck, -2, Job.Cuisine), new(2, Deck, 2, Job.Tissage), new(7, Deck, -1, Job.Memoire)],
        ShipKind.Peche => [new(-3, Deck, 0, Job.Cuisine), new(3, Deck, 0, Job.Maison)],
        _ => [],
    };

    /// <summary>Les postes des écumeurs sur leur pont ; le premier est celui du capitaine.</summary>
    public IReadOnlyList<Nest> Posts => Kind == ShipKind.Pirate
        ? [new(-6, Deck, 0, Job.Maison), new(-1, Deck, -2, Job.Maison), new(3, Deck, 2, Job.Maison), new(8, Deck, 1, Job.Maison)]
        : [];

    /// <summary>Ce qu'on échange à bord : au loin, on trouve ce qui est long à réunir à terre.</summary>
    public static IReadOnlyList<Recipe> Offers(ShipKind kind, Job job) => kind == ShipKind.Peche
        ? job == Job.Cuisine
            ? [new(Items.Poisson, 4, [(Items.Ble, 3)], Station.Hand), new(Items.PoissonGrille, 3, [(Items.Galette, 2)], Station.Hand)]
            : [new(Items.Filet, 1, [(Items.Duvet, 2)], Station.Hand), new((int)Block.Liane, 6, [(Items.Poisson, 2)], Station.Hand)]
        : job switch
        {
            Job.Cuisine => [new(Items.Nectar, 3, [(Items.Poisson, 3)], Station.Hand), new(Items.Ragout, 2, [(Items.Baie, 8)], Station.Hand)],
            Job.Tissage => [new(Items.Duvet, 3, [(Items.Ble, 8)], Station.Hand), new(Items.Graines, 8, [(Items.Baie, 5)], Station.Hand)],
            _ =>
            [
                new((int)Block.Cristal, 2, [(Items.PoissonGrille, 4)], Station.Hand),
                new((int)Block.Lanterne, 3, [((int)Block.Cristal, 1)], Station.Hand),
                new(Items.Rappel, 2, [(Items.Nectar, 3)], Station.Hand),
            ],
        };
}

public sealed partial class TerrainGenerator
{
    private const int ShipCell = 160;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), Ship?> _ships = new();

    /// <summary>Le navire de cette grande case de mer, ou null.</summary>
    public Ship? ShipIn(int cx, int cz) => _ships.GetOrAdd((cx, cz), cell => FindShip(cell.Item1, cell.Item2));

    private Ship? FindShip(int cx, int cz)
    {
        if (!Options.Structures) return null;
        var r = Noise.Hash(Seed + 120, cx, 0, cz);
        if (r % 100 >= 40) return null;
        int ex = 30 + (int)((r >> 7) % 100), ez = 30 + (int)((r >> 17) % 100);
        var x = cx * ShipCell + ex;
        var z = cz * ShipCell + ez;
        var draw = (int)((r >> 3) % 100);
        // La plus grande boucle qui reste en eau profonde, sans sortir de sa case.
        foreach (var (a, b) in ((int, int)[])[(40, 28), (32, 22), (24, 18), (18, 14), (13, 11)])
        {
            var (rx, rz) = (Math.Min(a, Math.Min(ex, ShipCell - ex) - 8), Math.Min(b, Math.Min(ez, ShipCell - ez) - 8));
            // Pas de pirates près du départ : on a le temps d'apprendre.
            var near = Math.Sqrt((double)x * x + (double)z * z) - Math.Max(rx, rz) < 300;
            var kind = draw < 40 ? ShipKind.Marchand : draw < 75 || near ? ShipKind.Peche : ShipKind.Pirate;
            var ship = new Ship(kind, x, z, r, rx, rz);
            // Ni navire contre les phares des galeries d'air.
            if (Seaworthy(ship) && !NearStation(x, z, Math.Max(rx, rz) + 24) && !TallWreckNear(x, z, Math.Max(rx, rz) + 18)) return ship;
        }
        return null;
    }

    /// <summary>Tout le long de la boucle : de l'eau profonde de la poupe à la proue, et aucun rocher.</summary>
    private bool Seaworthy(Ship ship)
    {
        var lap = Math.PI * (ship.RouteX + ship.RouteZ) / ship.Speed;
        var steps = (int)Math.Ceiling(Math.PI * (ship.RouteX + ship.RouteZ) / 6);
        for (var i = 0; i < steps; i++)
        {
            var pose = ship.PoseAt(lap * i / steps);
            for (var u = -ship.Half - 1; u <= ship.Half + 5; u += (ship.Half * 2 + 6) / 4)
            for (var v = -ship.Beam - 2; v <= ship.Beam + 2; v += ship.Beam + 2)
            {
                var (dx, dz) = pose.Turn(u, v);
                int x = (int)Math.Floor(pose.X + dx), z = (int)Math.Floor(pose.Z + dz);
                if (HeightAt(x, z) > WorldConst.SeaLevel - 5 || IsLake(x, z) || RockNear(x, z)) return false;
            }
        }
        return true;
    }

    /// <summary>Une aiguille de roche (ou son arche) à moins de quelques blocs.</summary>
    private bool RockNear(int x, int z)
    {
        var (sx, sz) = ((int)Math.Floor(x / (double)StackCell), (int)Math.Floor(z / (double)StackCell));
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
            if (StackIn(sx + dx, sz + dz) is { } s)
            {
                double ax = x - Math.Clamp(x, s.X, s.X + (s.Arch ? 11 : 0)), az = z - s.Z;
                if (ax * ax + az * az < (s.Radius + 5) * (s.Radius + 5)) return true;
            }
        return false;
    }

    public IEnumerable<Ship> ShipsAround(double x, double z, int cells)
    {
        var (cx, cz) = ((int)Math.Floor(x / ShipCell), (int)Math.Floor(z / ShipCell));
        for (var dz = -cells; dz <= cells; dz++)
        for (var dx = -cells; dx <= cells; dx++)
            if (ShipIn(cx + dx, cz + dz) is { } s) yield return s;
    }

    /// <summary>
    /// Les navires ne sont plus des blocs du monde ; seul le coffre des pirates est rangé sous la mer.
    /// Dans un monde enregistré avant cela, les morceaux déjà sauvegardés gardent leur ancien navire immobile
    /// (on ne touche pas aux sauvegardes), et le coffre du navire mobile peut y manquer.
    /// </summary>
    private void PlaceShips(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)ShipCell);
        for (var cz = Cell(oz); cz <= Cell(oz + 15); cz++)
        for (var cx = Cell(ox); cx <= Cell(ox + 15); cx++)
            if (ShipIn(cx, cz) is { Kind: ShipKind.Pirate } s)
                Treasure(chunk, ox, oz, s.X, s.Strongbox.Y, s.Z,
                    ((int)Block.Lunargent, 6), ((int)Block.Cristal, 5), (Items.Rappel, 3), (Items.PoissonGrille, 6));
    }
}

/// <summary>Les blocs d'un navire, dans son propre repère : construits une fois, puis déplacés tous ensemble.</summary>
public sealed class ShipHull
{
    public const int MinU = -16, MaxU = 20, MinV = -8, MaxV = 8, MinY = Ship.Deck - 4, MaxY = Ship.Deck + 22;
    private const int Wide = MaxU - MinU + 1, Deep = MaxV - MinV + 1, Tall = MaxY - MinY + 1;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Ship, ShipHull> Built = new();

    private readonly Block[] _blocks = new Block[Wide * Deep * Tall];

    public static ShipHull Of(Ship ship) => Built.GetOrAdd(ship, s => new ShipHull(s));

    public Block Get(int u, int y, int v) =>
        u is < MinU or > MaxU || v is < MinV or > MaxV || y is < MinY or > MaxY
            ? Block.Air : _blocks[((y - MinY) * Deep + v - MinV) * Wide + u - MinU];

    private void Set(int u, int y, int v, Block b)
    {
        if (u is >= MinU and <= MaxU && v is >= MinV and <= MaxV && y is >= MinY and <= MaxY)
            _blocks[((y - MinY) * Deep + v - MinV) * Wide + u - MinU] = b;
    }

    private ShipHull(Ship s) => Build(s);

    /// <summary>
    /// Les triangles du navire, par cubes de 16 ; chaque coin est donné dans le repère du navire.
    /// On pose la coque dans un petit monde à part pour réutiliser le dessin du terrain (ombres et lanternes).
    /// </summary>
    public List<(int U, int Y, int V, MeshData Solid, MeshData Liquid)> Meshes()
    {
        const int Off = 32;
        var yard = new World(0);
        for (var cz = 0; cz <= 4; cz++)
        for (var cx = 0; cx <= 4; cx++)
        {
            var chunk = new Chunk(new ChunkPos(cx, cz));
            chunk.SetGround(new int[256]);
            yard.Insert(chunk);
        }
        for (var y = MinY; y <= MaxY; y++)
        for (var v = MinV; v <= MaxV; v++)
        for (var u = MinU; u <= MaxU; u++)
            if (Get(u, y, v) is var b && b != Block.Air)
            {
                yard.TryGet(ChunkPos.Of(u + Off, v + Off), out var chunk);
                chunk.Set((u + Off) & 15, y, (v + Off) & 15, b);
            }
        var parts = new List<(int, int, int, MeshData, MeshData)>();
        for (var section = MinY >> 4; section <= MaxY >> 4; section++)
        for (var cz = 1; cz <= 3; cz++)
        for (var cx = 1; cx <= 3; cx++)
            if (SectionSnapshot.Capture(yard, new ChunkPos(cx, cz), section) is { } snapshot)
            {
                var (solid, liquid) = Mesher.Build(snapshot);
                if (!solid.IsEmpty || !liquid.IsEmpty) parts.Add((cx * 16 - Off, section * 16, cz * 16 - Off, solid, liquid));
            }
        return parts;
    }

    private void Build(Ship s)
    {
        // Chaque sorte a son bois et sa toile : la mer pour les marchands, les lacs pour les pêcheurs, la nuit pour les pirates.
        var family = s.Kind switch { ShipKind.Marchand => 6, ShipKind.Peche => 4, _ => 5 };
        var a = new Architect(Set, family, 0, Ship.Deck, 0);
        int half = s.Half, beam = s.Beam;
        // Fin aux deux bouts, large au milieu.
        int Width(int i) => (int)Math.Round(beam * (1 - Math.Pow(Math.Abs(i) / (double)(half + 0.6), 3)));

        // La coque : elle se resserre sous l'eau ; la cale reste sèche.
        for (var i = -half; i <= half; i++)
        for (var y = -4; y <= 0; y++)
        {
            var w = Width(i) - Math.Max(0, -y - 2);
            if (w < 0) continue;
            for (var z = -w; z <= w; z++)
            {
                var side = Math.Abs(z) == w || y == -4 || Math.Abs(i) == half;
                if (y == 0) a.Put(i, y, z, Math.Abs(z) == w ? "Rondin" : "Planches");
                else if (side) a.Put(i, y, z, y == -1 ? "Lambris" : "Planches");
                else a.Air(i, y, z);
            }
            if (y == -3 && i % 4 == 0 && w > 1) a.Put(i, y, 0, i % 8 == 0 ? "Caisse" : "Tonneau");
        }
        // Au-dessus du pont : rien que le navire (et le garde-corps, ouvert au milieu pour monter à bord).
        for (var i = -half; i <= half; i++)
        for (var z = -Width(i); z <= Width(i); z++)
        {
            for (var y = 1; y <= 22; y++) a.Air(i, y, z);
            if ((Math.Abs(z) == Width(i) || Math.Abs(i) == half) && Math.Abs(i) > 1) a.Put(i, 1, z, "Clôture");
        }
        // La proue et la poupe se relèvent : la silhouette d'un vrai navire.
        for (var i = -half; i <= half; i++)
        {
            if (Math.Abs(i) < half - 2) continue;
            var w = Width(i);
            foreach (var z in (int[])[-w, w])
            {
                a.Put(i, 1, z, "Planches");
                if (Math.Abs(i) >= half - 1) a.Put(i, 2, z, "Clôture");
            }
        }
        // Deux marches depuis l'eau, de chaque côté.
        foreach (var side in (int[])[-1, 1])
            for (var i = -1; i <= 1; i++)
            {
                a.Put(i, -1, side * (beam + 1), "Planches");
                a.Put(i, -2, side * (beam + 2), "Planches");
            }

        // Le château arrière et sa cabine, sur les grands navires.
        if (s.Kind != ShipKind.Peche)
        {
            for (var i = -half + 1; i <= -half + 5; i++)
            for (var z = -Width(i) + 1; z <= Width(i) - 1; z++)
            {
                var wall = i == -half + 1 || i == -half + 5 || Math.Abs(z) == Width(i) - 1;
                var door = i == -half + 5 && z == 0;
                for (var y = 1; y <= 3; y++)
                    if (wall && !(door && y < 3)) a.Put(i, y, z, y == 2 && (z + i) % 2 == 0 && !door ? "Vitre" : "Lambris");
                    else a.Air(i, y, z);
                a.Put(i, 4, z, "Planches");
                if (wall) a.Put(i, 5, z, "Clôture");
            }
            a.Put(-half + 3, 3, 0, "Lanterne suspendue");
            a.Put(-half + 2, 1, 0, "Table");
            a.Put(-half + 2, 1, 1, "Tonneau");
            // Le butin des écumeurs, au fond de leur cabine.
            if (s.Kind == ShipKind.Pirate) a.Raw(s.Cabin.U, 1, s.Cabin.V, Block.Coffre);
        }

        // La proue : un beaupré et son fanal.
        for (var k = 1; k <= 4; k++) a.Put(half + k, 1 + k / 2, 0, "Rondin");
        a.Put(half + 4, 4, 0, "Grappe de cristaux");

        // Les mâts, leurs vergues et leurs voiles gonflées par le vent.
        (int At, int Tall)[] masts = s.Kind == ShipKind.Peche ? [(0, 11)] : [(-3, 19), (6, 15)];
        foreach (var (at, tall) in masts)
        {
            var span = beam + (tall > 12 ? 1 : 0);
            for (var y = tall - 2; y >= 5; y--)
            {
                // La toile se rétrécit vers le haut et le bas ; chez les pirates, elle est en lambeaux.
                var w = y > tall - 4 ? span - 2 : y < 7 ? span - 1 : span;
                var bulge = y > 6 && y < tall - 3 ? 1 : 0;
                for (var z = -w; z <= w; z++)
                {
                    if (s.Kind == ShipKind.Pirate && Noise.Hash((long)s.Seed + 121, at, y, z) % 7 == 0) continue;
                    var stripe = s.Kind == ShipKind.Marchand && (z + span) % 4 == 0 || s.Kind == ShipKind.Pirate && Math.Abs(z) + Math.Abs(y - tall / 2 - 2) < 3;
                    a.Put(at + 1 + (Math.Abs(z) < w - 1 ? bulge : 0), y, z, stripe ? "Étoffe brodée" : "Étoffe");
                }
            }
            for (var y = 1; y <= tall; y++) a.Put(at, y, 0, "Rondin");
            for (var z = -span; z <= span; z++) a.Put(at, tall - 1, z, "Poutre", 1);
            foreach (var z in (int[])[-span, span]) a.Put(at, tall - 2, z, "Lanterne suspendue");
            a.Put(at, tall + 1, 0, s.Kind == ShipKind.Pirate ? "Brasero" : "Grappe de cristaux");
        }

        // Ce qui traîne sur le pont.
        if (s.Kind == ShipKind.Peche)
        {
            for (var i = 3; i <= 6; i++) a.Put(i, 2, -Width(i), "Treillis");
            a.Put(5, 1, 1, "Tonneau");
            a.Put(-6, 1, 0, "Caisse");
            a.Put(-5, 1, 1, "Tonneau");
        }
        else
        {
            a.Put(9, 1, -1, "Caisse");
            a.Put(9, 1, 0, "Caisse");
            a.Put(9, 2, 0, "Tonneau");
            a.Put(1, 1, -beam + 1, "Tonneau");
            if (s.Kind == ShipKind.Marchand)
                for (var i = 1; i <= 4; i++)
                for (var z = 3; z <= 4; z++) a.Put(i, 3, z, "Tapis");
        }
    }
}
