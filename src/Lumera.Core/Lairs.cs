namespace Lumera.Core;

/// <summary>L'antre d'un boss : unique dans le monde, toujours au même endroit pour une graine.</summary>
public sealed record Lair(Species Boss, string Name, int X, int Ground, int Z);

/// <summary>Les antres des boss. Leurs constructions ne sortent que dans les nouveaux mondes (relief 7).</summary>
public sealed partial class TerrainGenerator
{
    public const int LairRelief = 7;
    private bool HasLairs => Relief >= LairRelief && Options.Structures;

    /// <summary>Jusqu'où va la construction d'un antre, et jusqu'où le paysage se raccorde.</summary>
    public const int LairReach = 24, LairEdge = 40;

    private Lair[]? _lairs;

    /// <summary>Les cinq antres. Le calcul ne dépend que du relief naturel : deux fils peuvent le refaire sans danger.</summary>
    public IReadOnlyList<Lair> Lairs => _lairs ??= FindLairs();

    private Lair[] FindLairs()
    {
        var found = new List<Lair>();
        var first = (int)(Noise.Hash(Seed + 300, 0, 0, 0) % 16);
        Add(Species.HydreRoseaux, "Marais de l'hydre", first, (x, z, h) => Lake(x, z) > 0.6 && h <= WorldConst.SeaLevel);
        Add(Species.GuivreCavernes, "Fosse de la guivre", first + 3, (x, z, h) => Dry(x, z, h, 206, 246));
        Add(Species.HarpieOrage, "Aire d'orage", first + 6, (x, z, h) => Dry(x, z, h, 205, 262));
        Add(Species.LeviathanNuages, "Autel des nuées", first + 10, (x, z, h) => Dry(x, z, h, 198, 250));
        Add(Species.Leviathan, "Cercle englouti", first + 13, (x, z, h) =>
            h <= WorldConst.SeaLevel - 22 && NaturalHeight(x + 18, z) <= WorldConst.SeaLevel - 18 && NaturalHeight(x - 18, z) <= WorldConst.SeaLevel - 18 &&
            NaturalHeight(x, z + 18) <= WorldConst.SeaLevel - 18 && NaturalHeight(x, z - 18) <= WorldConst.SeaLevel - 18);
        return [.. found];

        bool Dry(int x, int z, int h, int low, int high) =>
            h >= low && h <= high && Canyon(x, z) < 0.2 && Mist(x, z) < 0.2 && Lake(x, z) < 0.2 && !IsJungle(x, z, h) &&
            Math.Abs(NaturalHeight(x + 24, z) - h) < 9 && Math.Abs(NaturalHeight(x - 24, z) - h) < 9 &&
            Math.Abs(NaturalHeight(x, z + 24) - h) < 9 && Math.Abs(NaturalHeight(x, z - 24) - h) < 9;

        void Add(Species boss, string name, int bearing, Func<int, int, int, bool> fits)
        {
            // On s'éloigne en spirale depuis le cap choisi, puis on essaie les caps voisins.
            for (var far = 420; far <= 6000; far += 40)
            for (var turn = 0; turn < 16; turn++)
            {
                var (cx, cz) = Compass[(bearing + (turn % 2 == 0 ? turn / 2 : 16 - (turn + 1) / 2)) % 16];
                int x = cx * far / 100, z = cz * far / 100, h = NaturalHeight(x, z);
                if (!fits(x, z, h) || found.Any(l => Math.Abs(l.X - x) < 200 && Math.Abs(l.Z - z) < 200) ||
                    Math.Abs(x - WorldTree.X) < 200 && Math.Abs(z - WorldTree.Z) < 200) continue;
                static int Cell(int a) => (int)Math.Floor(a / (double)RareCell);
                if (RareIn(Cell(x), Cell(z)) is { } rare && Math.Abs(rare.X - x) < 130 && Math.Abs(rare.Z - z) < 130) continue;
                var ground = boss == Species.HydreRoseaux ? WorldConst.SeaLevel : h;
                found.Add(new(boss, name, x, ground, z));
                return;
            }
        }
    }

    /// <summary>Vrai à moins de <paramref name="margin"/> blocs de l'emprise d'un antre.</summary>
    public bool NearLair(int x, int z, int margin)
    {
        if (!HasLairs) return false;
        foreach (var l in Lairs)
            if (Math.Abs(x - l.X) < LairReach + margin && Math.Abs(z - l.Z) < LairReach + margin) return true;
        return false;
    }

    /// <summary>Le sol d'un antre : une aire plate (ou la fosse de la guivre, ou l'îlot de l'hydre), raccordée au paysage.</summary>
    private int LairLand(int x, int z, int height)
    {
        foreach (var l in Lairs)
        {
            if (l.Boss == Species.Leviathan) continue;
            long dx = x - l.X, dz = z - l.Z, d2 = dx * dx + dz * dz;
            if (d2 >= LairEdge * LairEdge) continue;
            var far = (int)Math.Sqrt(d2);
            var shaped = l.Boss switch
            {
                // Des gradins d'un bloc descendent jusqu'au fond : on en ressort à pied.
                Species.GuivreCavernes => l.Ground - Math.Clamp(LairReach - far, 0, 9),
                // Un îlot sec au milieu d'une eau peu profonde.
                Species.HydreRoseaux => far <= 17 ? l.Ground : far <= LairReach ? l.Ground - 1 : height,
                _ => l.Ground,
            };
            if (far <= LairReach) return shaped;
            var t = (far - LairReach) * 256 / (LairEdge - LairReach);
            var blend = t * t * (768 - 2 * t) / 65536;
            return shaped + (height - shaped) * blend / 256;
        }
        return height;
    }

    private void PlaceLairs(Chunk chunk, int ox, int oz)
    {
        foreach (var l in Lairs)
        {
            if (l.X + LairReach < ox || l.X - LairReach > ox + 15 || l.Z + LairReach < oz || l.Z - LairReach > oz + 15) continue;
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                int lx = ox + x - l.X, lz = oz + z - l.Z;
                var far = Math.Sqrt(lx * lx + lz * lz);
                if (far > LairReach) continue;
                var floor = chunk.GeneratedGround(x, z);
                // La place est nette : ni plante ni arbre ne gênent le combat.
                if (l.Boss != Species.Leviathan)
                    for (var y = floor + 1; y <= l.Ground + 24 && y < WorldConst.Height; y++)
                        chunk.Set(x, y, z, y <= WorldConst.SeaLevel ? Block.Eau : Block.Air);
                switch (l.Boss)
                {
                    case Species.HydreRoseaux: Marsh(floor, far); break;
                    case Species.GuivreCavernes: Pit(floor, far); break;
                    case Species.HarpieOrage: Eyrie(floor, far); break;
                    case Species.LeviathanNuages: Shrine(floor, far); break;
                    default: Sunken(floor, far); break;
                }

                void Put(int y, Block b) { if ((uint)y < WorldConst.Height) chunk.Set(x, y, z, b); }
                void Column(int from, int height, Block body, Block top)
                {
                    for (var i = 1; i <= height; i++) Put(from + i, i == height ? top : body);
                }
                // Douze bornes (ou moins) réparties en rond : vrai si cette case est l'une d'elles.
                bool Ring(int count, double radius, double thick, out int which)
                {
                    for (which = 0; which < count; which++)
                    {
                        var a = which * Math.Tau / count + 0.3;
                        double px = lx - Math.Cos(a) * radius, pz = lz - Math.Sin(a) * radius;
                        if (px * px + pz * pz <= thick * thick) return true;
                    }
                    return false;
                }

                void Marsh(int g, double d)
                {
                    var r = Noise.Hash(Seed + 301, ox + x, 0, oz + z) % 100;
                    if (d <= 17) Put(g, d < 6 || r < 22 ? Block.Vase : Block.Mousse);
                    // De grands troncs morts coiffés de mousse, et des roseaux en couronne.
                    if (Ring(9, 19, 1.3, out var i)) Column(g, 6 + i % 3 * 2 + 1, Block.TroncSombre, Block.Mousse);
                    else if (d is > 15 and < 18 && r < 45) Put(g + 1, Block.Roseau);
                    else if (d is > 18.5 and < 23 && g < WorldConst.SeaLevel && r < 25) Put(WorldConst.SeaLevel + 1, Block.Nenuphar);
                }

                void Pit(int g, double d)
                {
                    var r = Noise.Hash(Seed + 302, ox + x, 0, oz + z) % 100;
                    Put(g, d < 15 ? r < 30 ? Block.Basalte : Block.Ardoise : Block.Pierre);
                    // Des côtes géantes en arceaux, et des grappes de cristaux dans les parois.
                    if (Ring(10, 14, 0.8, out var i)) Column(g, 5 + i % 2 * 3, Block.OsFossile, Block.OsFossile);
                    else if (Ring(10, 12.6, 0.8, out var j) && j % 2 == 1) { Put(g + 7, Block.OsFossile); Put(g + 8, Block.OsFossile); }
                    else if (d is > 15 and < 19 && r < 5) Column(g, 2 + (int)(r % 3), Block.Cristal, Block.Lunargent);
                }

                void Eyrie(int g, double d)
                {
                    Put(g, d < 16 ? (int)d % 5 == 0 ? Block.PierreSculptee : Block.Basalte : Block.Pierre);
                    // Six aiguilles frappées par la foudre, de hauteurs différentes.
                    if (Ring(6, 18, 2.2, out var i))
                        Column(g, 9 + i * 2 - (Ring(6, 18, 1, out _) ? 0 : 3), Block.Basalte, Ring(6, 18, 1, out _) ? Block.Cristal : Block.Basalte);
                    // Au centre, le grand nid de bois noir.
                    else if (d is > 4 and <= 6) { Put(g + 1, Block.TroncSombre); if (Noise.Hash(Seed + 303, lx, 0, lz) % 3 == 0) Put(g + 2, Block.Racines); }
                    else if (d <= 1.5) Put(g + 1, Block.Cristal);
                }

                void Shrine(int g, double d)
                {
                    Put(g, d < 17 ? (int)d % 4 == 0 ? Block.Lunargent : (lx + lz) % 7 == 0 ? Block.PaveNacre : Block.PierreSculptee : Block.PierreMoussue);
                    // Quatre hautes colonnes à lanternes, et une couronne de colonnes basses.
                    if (Ring(4, 19, 1.8, out _)) Column(g, 14, Block.PierreSculptee, Block.Lanterne);
                    else if (Ring(12, 22, 0.8, out var i)) Column(g, 3 + i % 2 * 2, Block.PierreMoussue, Block.Lanterne);
                }

                void Sunken(int g, double d)
                {
                    if (d < 6) Put(g, Block.PaveNacre);
                    // Des colonnes brisées sur le fond, coiffées de lumière.
                    if (Ring(10, 17, 1.5, out var i))
                        for (var y = 1; y <= 5 + i * 3 % 7; y++)
                            Put(g + y, y == 5 + i * 3 % 7 ? Block.Lunargent : Block.PierreMoussue);
                    else if (d <= 1.2) Column(g, 4, Block.PierreSculptee, Block.Cristal);
                }
            }
        }
    }
}
