namespace Lumera.Core;

/// <summary>Les antres des quatre légendaires, bien plus loin que ceux des boss.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>Jusqu'où va la construction, et jusqu'où le paysage se raccorde.</summary>
    public const int LegendReach = 30, LegendEdge = 52;

    private Lair[]? _legendLairs;

    public IReadOnlyList<Lair> LegendLairs => !HasLairs ? [] : _legendLairs ??= FindLegendLairs();

    private Lair[] FindLegendLairs()
    {
        var found = new List<Lair>();
        var first = (int)(Noise.Hash(Seed + 600, 0, 0, 0) % 16);
        Add(Species.FeeDragonAncestrale, "Jardin de cristal", first + 1);
        Add(Species.DrakeAncestral, "Cirque de basalte", first + 5);
        Add(Species.BasilicAncestral, "Cour des statues", first + 9);
        Add(Species.OrqueAncestrale, "Anneau des marées", first + 13);
        return [.. found];

        bool Fits(Species s, int x, int z, int h)
        {
            var around = new[] { NaturalHeight(x + 32, z), NaturalHeight(x - 32, z), NaturalHeight(x, z + 32), NaturalHeight(x, z - 32),
                NaturalHeight(x + 16, z + 16), NaturalHeight(x - 16, z - 16) };
            if (s == Species.OrqueAncestrale) return h <= WorldConst.SeaLevel - 16 && around.All(a => a <= WorldConst.SeaLevel - 12);
            return h >= WorldConst.SeaLevel + 6 && h <= 258 && Canyon(x, z) < 0.2 && Mist(x, z) < 0.2 && Lake(x, z) < 0.2 &&
                   !IsJungle(x, z, h) && around.All(a => Math.Abs(a - h) < 12 && a >= WorldConst.SeaLevel);
        }

        void Add(Species species, string name, int bearing)
        {
            for (var far = 900; far <= 9000; far += 48)
            for (var turn = 0; turn < 16; turn++)
            {
                var (cx, cz) = Compass[(bearing + (turn % 2 == 0 ? turn / 2 : 16 - (turn + 1) / 2)) % 16];
                int x = cx * far / 100, z = cz * far / 100, h = NaturalHeight(x, z);
                if (!Fits(species, x, z, h) || found.Any(l => Math.Abs(l.X - x) < 400 && Math.Abs(l.Z - z) < 400) ||
                    Lairs.Any(l => Math.Abs(l.X - x) < 220 && Math.Abs(l.Z - z) < 220) ||
                    Math.Abs(x - WorldTree.X) < 260 && Math.Abs(z - WorldTree.Z) < 260) continue;
                static int Cell(int a) => (int)Math.Floor(a / (double)RareCell);
                if (RareIn(Cell(x), Cell(z)) is { } rare && Math.Abs(rare.X - x) < 140 && Math.Abs(rare.Z - z) < 140) continue;
                found.Add(new(species, name, x, species == Species.OrqueAncestrale ? WorldConst.SeaLevel : h, z));
                return;
            }
        }
    }

    /// <summary>Une grande aire plate, raccordée au paysage (l'orque garde son fond marin).</summary>
    private int LegendLand(int x, int z, int height)
    {
        foreach (var l in LegendLairs)
        {
            if (l.Boss == Species.OrqueAncestrale) continue;
            long dx = x - l.X, dz = z - l.Z, d2 = dx * dx + dz * dz;
            if (d2 >= LegendEdge * LegendEdge) continue;
            var far = (int)Math.Sqrt(d2);
            if (far <= LegendReach) return l.Ground;
            var t = (far - LegendReach) * 256 / (LegendEdge - LegendReach);
            var blend = t * t * (768 - 2 * t) / 65536;
            return l.Ground + (height - l.Ground) * blend / 256;
        }
        return height;
    }

    private void PlaceLegendLairs(Chunk chunk, int ox, int oz)
    {
        foreach (var l in LegendLairs)
        {
            if (l.X + LegendReach < ox || l.X - LegendReach > ox + 15 || l.Z + LegendReach < oz || l.Z - LegendReach > oz + 15) continue;
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                int lx = ox + x - l.X, lz = oz + z - l.Z;
                var d = Math.Sqrt(lx * lx + lz * lz);
                if (d > LegendReach) continue;
                var floor = chunk.GeneratedGround(x, z);
                var sea = l.Boss == Species.OrqueAncestrale;
                // La place est nette : rien ne traverse la bête endormie.
                for (var y = sea ? WorldConst.SeaLevel - 8 : floor + 1; y <= l.Ground + 30 && y < WorldConst.Height; y++)
                    chunk.Set(x, y, z, y <= WorldConst.SeaLevel ? Block.Eau : Block.Air);
                var r = Noise.Hash(Seed + 601, ox + x, 0, oz + z) % 100;

                void Put(int y, Block b) { if ((uint)y < WorldConst.Height) chunk.Set(x, y, z, b); }
                // Des bornes réparties en rond : vrai si cette case est à moins de « thick » de l'une d'elles.
                bool Ring(int count, double radius, double thick, out int which, double turn = 0.2)
                {
                    for (which = 0; which < count; which++)
                    {
                        var a = which * Math.Tau / count + turn;
                        double px = lx - Math.Cos(a) * radius, pz = lz - Math.Sin(a) * radius;
                        if (px * px + pz * pz <= thick * thick) return true;
                    }
                    return false;
                }
                void Column(int height, Block body, Block top)
                {
                    for (var i = 1; i <= height; i++) Put(floor + i, i == height ? top : body);
                }

                switch (l.Boss)
                {
                    case Species.FeeDragonAncestrale:
                        Put(floor, (int)d % 9 == 0 ? Block.PaveNacre : d < 26 && r < 8 ? Block.PaveNacre : Block.Mousse);
                        // Huit hautes aiguilles de cristal et un cercle de lanternes.
                        if (Ring(8, 26, 1.7, out var i)) Column(9 + i % 2 * 5 - (Ring(8, 26, 0.8, out _) ? 0 : 4), Block.Cristal, Block.Cristal);
                        else if (Ring(16, 21, 0.6, out _, 0.4)) Column(2, Block.Nacre, Block.Lanterne);
                        break;
                    case Species.DrakeAncestral:
                        Put(floor, Math.Abs(lx * lz) % 61 < 2 || (int)d == 19 ? Block.AmbreBraise : r < 30 ? Block.Ardoise : Block.Basalte);
                        // Neuf crocs de basalte, coiffés de braise.
                        if (Ring(9, 25, 2.6, out var j))
                        {
                            var tall = 8 + j * 3 % 9;
                            Column(Ring(9, 25, 1.1, out _) ? tall : Ring(9, 25, 1.9, out _) ? tall - 4 : tall - 7,
                                Block.Basalte, Ring(9, 25, 1.1, out _) ? Block.AmbreBraise : Block.Basalte);
                        }
                        break;
                    case Species.BasilicAncestral:
                        Put(floor, (lx + lz + 200) % 8 == 0 || (lx - lz + 200) % 8 == 0 ? Block.PierreSculptee : Block.PierreMoussue);
                        // Des statues pétrifiées sur leur socle, et des grappes de cristaux.
                        if (Ring(10, 24, 2.2, out var k))
                        {
                            Column(2, Block.PierreSculptee, Block.PierreSculptee);
                            if (Ring(10, 24, 1.1, out _))
                                for (var y = 3; y <= 6 + k % 3; y++) Put(floor + y, y == 6 + k % 3 ? Block.PierreMoussue : Block.Pierre);
                        }
                        else if (d is > 27 and < 30 && r < 7) Column(2 + (int)(r % 3), Block.Cristal, Block.Lunargent);
                        break;
                    default:
                        // Douze colonnes qui sortent de l'eau, et un fond de nacre.
                        if (d < 14) Put(floor, Block.PaveNacre);
                        if (Ring(12, 26, 1.5, out var n))
                        {
                            var top = WorldConst.SeaLevel + 4 + n % 3 * 2;
                            for (var y = floor + 1; y <= top; y++) Put(y, y == top ? Block.Lanterne : y == top - 1 ? Block.Nacre : Block.PierreMoussue);
                        }
                        break;
                }
            }
        }
    }
}
