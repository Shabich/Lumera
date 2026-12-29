namespace Lumera.Core;

/// <summary>
/// L'arbre-monde, construit comme un arbre pousse : chaque grande racine remonte le terrain, se tord dans
/// le tronc, puis devient une grosse branche ; les branches se divisent, et le feuillage vient dessus.
/// </summary>
public sealed partial class TerrainGenerator
{
    /// <summary>Une boule de bois de la charpente.</summary>
    private readonly record struct Knot(double X, double Y, double Z, double R, bool Root);

    /// <summary>Un bouquet de feuilles : large, peu épais, au bord bosselé.</summary>
    private readonly record struct Tuft(int X, int Y, int Z, int R, int Thick);

    private sealed record Frame(Knot[] Wood, Tuft[] Leaves);

    private Frame? _tree;

    /// <summary>Passe par tous les points, sans angle (courbe de Catmull-Rom).</summary>
    private static IEnumerable<(double X, double Y, double Z, double R, double T)> Curve((double X, double Y, double Z, double R)[] p)
    {
        for (var i = 0; i + 1 < p.Length; i++)
        {
            var (a, b, c, d) = (p[Math.Max(0, i - 1)], p[i], p[i + 1], p[Math.Min(p.Length - 1, i + 2)]);
            var length = Math.Sqrt((c.X - b.X) * (c.X - b.X) + (c.Y - b.Y) * (c.Y - b.Y) + (c.Z - b.Z) * (c.Z - b.Z));
            var steps = Math.Max(1, (int)(length / 1.1));
            for (var k = 0; k < steps; k++)
            {
                double t = k / (double)steps, t2 = t * t, t3 = t2 * t;
                double At(double a0, double b0, double c0, double d0) =>
                    0.5 * (2 * b0 + (c0 - a0) * t + (2 * a0 - 5 * b0 + 4 * c0 - d0) * t2 + (3 * b0 - a0 - 3 * c0 + d0) * t3);
                yield return (At(a.X, b.X, c.X, d.X), At(a.Y, b.Y, c.Y, d.Y), At(a.Z, b.Z, c.Z, d.Z),
                    b.R + (c.R - b.R) * t, (i + t) / (p.Length - 1));
            }
        }
    }

    private Frame Grown(RarePlace p)
    {
        if (_tree is { } known) return known;
        var wood = new List<Knot>();
        var leaves = new List<Tuft>();
        var g = p.Ground;
        double Chance(int a, int b) => Noise.Hash(Seed + 115, a, b, 0) % 1000 / 1000.0;

        // Un point autour de l'axe : angle, distance, hauteur au-dessus du sol du pied, épaisseur.
        (double X, double Y, double Z, double R) Polar(double angle, double far, double up, double thick) =>
            (p.X + Math.Cos(angle) * far, g + up, p.Z + Math.Sin(angle) * far, thick);
        // Au sol : la racine épouse le terrain.
        (double X, double Y, double Z, double R) OnGround(double angle, double far, double lift, double thick)
        {
            var at = Polar(angle, far, 0, thick);
            return (at.X, HeightAt((int)Math.Round(at.X), (int)Math.Round(at.Z)) + lift, at.Z, thick);
        }

        // Le dôme que rien ne dépasse : haut au milieu, plus bas sur le pourtour.
        double Ceiling(double x, double z) =>
            g + 91 + 30 * Math.Max(0, 1 - ((x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z)) / (74.0 * 74.0));
        void Leafy(double x, double y, double z, int r, int thick) =>
            leaves.Add(new((int)Math.Round(x), (int)Math.Round(Math.Min(y, Ceiling(x, z))), (int)Math.Round(z), r, thick));

        // Une branche secondaire : elle part en arc, monte, et porte un bouquet ; des rameaux partent d'elle.
        void Branch((double X, double Y, double Z, double R) from, double angle, double reach, double rise, int seed, bool twigs)
        {
            var bend = angle + (Chance(seed, 1) - 0.5) * 0.9;
            var mid = (from.X + Math.Cos(angle) * reach * 0.5, from.Y + rise * 0.7, from.Z + Math.Sin(angle) * reach * 0.5, from.R * 0.65);
            var end = (from.X + Math.Cos(bend) * reach, from.Y + rise + (Chance(seed, 2) - 0.3) * 6, from.Z + Math.Sin(bend) * reach, 0.8);
            foreach (var k in Curve([from, mid, end])) wood.Add(new(k.X, Math.Min(k.Y, Ceiling(k.X, k.Z)), k.Z, k.R, false));
            Leafy(end.Item1, end.Item2 + 2, end.Item3, 8 + (int)(Chance(seed, 3) * 4), 4 + (int)(Chance(seed, 4) * 3));
            if (!twigs) return;
            for (var side = -1; side <= 1; side += 2)
                Branch(mid, bend + side * (0.8 + Chance(seed, 5 + side) * 0.5), reach * 0.45, rise * 0.35 + 3, seed * 7 + side + 3, false);
        }

        // Huit brins : racine → tronc (en vrille) → grosse branche.
        const int Strands = 8;
        for (var i = 0; i < Strands; i++)
        {
            var a = i * Math.Tau / Strands + (Chance(i, 10) - 0.5) * 0.35;
            var turn = 0.9 + (Chance(i, 11) - 0.5) * 0.5; // la vrille, dans le même sens pour tous
            var reach = 56 + Chance(i, 12) * 22;
            var fork = 58 + Chance(i, 13) * 22;          // chacun quitte le tronc à sa hauteur
            var far = 40 + Chance(i, 14) * 16;           // jusqu'où va la branche
            var high = 84 + Chance(i, 15) * 10;
            var wander = (Chance(i, 16) - 0.5) * 0.6;
            (double X, double Y, double Z, double R)[] path =
            [
                OnGround(a - 0.55 + wander, reach, -0.5, 1),
                OnGround(a - 0.3 - wander, reach * 0.62, 1.8, 2.8),
                OnGround(a - 0.22 + wander * 0.5, 28, 5, 4.4),
                Polar(a, 17, 13, 5.4),
                Polar(a + turn * 0.3, 11, 27, 4.8),
                Polar(a + turn * 0.65, 8.5, 45, 4.1),
                Polar(a + turn, 9.5, fork, 4.2),
                Polar(a + turn + 0.18, 22, fork + (high - fork) * 0.55, 3.6),
                Polar(a + turn + 0.05 + wander, far, high, 2.4),
                Polar(a + turn + wander * 1.8, far + 10, high + 1 + (Chance(i, 17) - 0.5) * 8, 1),
            ];
            var sample = 0;
            var next = 0;
            double[] sprouts = [0.64, 0.74, 0.82, 0.9];
            foreach (var k in Curve(path))
            {
                var thick = k.R * (1 + 0.14 * Math.Sin(sample++ * 0.23 + i)); // des nœuds
                wood.Add(new(k.X, Math.Min(k.Y, Ceiling(k.X, k.Z)), k.Z, thick, k.T < 0.34));
                if (next >= sprouts.Length || k.T < sprouts[next]) continue;
                var side = (next + i) % 2 == 0 ? 1 : -1;
                var away = Math.Atan2(k.Z - p.Z, k.X - p.X) + side * (0.7 + Chance(i, 20 + next) * 0.6);
                Branch((k.X, k.Y, k.Z, k.R * 0.75), away, 16 + Chance(i, 24 + next) * 14, 5 + Chance(i, 28 + next) * 14, i * 31 + next, true);
                next++;
            }
            var tip = path[^1];
            Leafy(tip.X, tip.Y + 2, tip.Z, 11, 6);
            // Une petite racine qui se sépare de la grande.
            var split = OnGround(a - 0.3 - wander, reach * 0.55, 0.6, 2);
            foreach (var k in Curve([split, OnGround(a + 0.25 + wander, reach * 0.66, 0.4, 1.5), OnGround(a + 0.5, reach * 0.86, -0.5, 0.8)]))
                wood.Add(new(k.X, k.Y, k.Z, k.R, true));
        }

        // La flèche : trois brins montent au cœur de la couronne et se divisent.
        for (var i = 0; i < 3; i++)
        {
            var a = i * Math.Tau / 3 + 0.7;
            var top = Polar(a + 1.2, 14 + Chance(i, 40) * 10, 100 + Chance(i, 41) * 8, 1.4);
            foreach (var k in Curve([Polar(a, 4, 48, 4), Polar(a + 0.5, 5, 74, 3.6), Polar(a + 1, 9, 96, 2.8), top]))
                wood.Add(new(k.X, k.Y, k.Z, k.R, false));
            Leafy(top.X, top.Y + 2, top.Z, 12, 6);
            for (var b = 0; b < 3; b++)
                Branch(Polar(a + 0.6 + b * 0.3, 6 + b * 1.5, 78 + b * 6, 2.4), a + b * 2.2, 24 + Chance(i, 42 + b) * 12, 3 + b * 2, 500 + i * 9 + b, true);
        }

        // La couronne d'un seul tenant : des bouquets semés dans un dôme large, plat dessous.
        for (var i = 0; i < 260; i++)
        {
            var angle = i * 2.39996;                       // l'angle d'or : bien répartis, jamais alignés
            var far = 68 * Math.Sqrt((i + 0.5) / 260) * (0.9 + Chance(i, 53) * 0.2);
            var dome = 32 * Math.Max(0, 1 - far * far / (74.0 * 74.0));
            // Des lobes : le pourtour avance et recule.
            far *= 1 + 0.12 * Math.Sin(angle * 5 + 1);
            Leafy(p.X + Math.Cos(angle) * far, g + 88 + Math.Pow(Chance(i, 50), 0.8) * dome + Math.Sin(angle * 2 + far / 15) * 3,
                p.Z + Math.Sin(angle) * far, 7 + (int)(Chance(i, 51) * 6), 5 + (int)(Chance(i, 52) * 4));
        }
        return _tree = new(wood.ToArray(), leaves.ToArray()); // publié entier : la génération tourne sur plusieurs fils
    }

    private void BuildWorldTree(Chunk chunk, int ox, int oz, RarePlace p)
    {
        var g = p.Ground;
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        bool Outside(double x, double z, double reach) => x + reach < ox || x - reach > ox + 15 || z + reach < oz || z - reach > oz + 15;

        // L'écorce en longues stries de trois tons ; de rares veines de lumière : le réseau de Lumera y affleure.
        Block Bark(int x, int y, int z)
        {
            if (Noise.Value3(Seed + 103, x * 3, y / 2, z * 3, 6) > 60500) return Block.ChapeauLueur;
            var stripe = Noise.Value3(Seed + 111, x * 5, y / 7, z * 5, 7);
            return stripe > 43000 ? Block.Tronc : stripe < 27000 ? Block.TroncSombre : Block.TroncVoute;
        }

        var frame = Grown(p);
        // L'âme du tronc : les brins s'enroulent autour et la débordent, ce qui le cannelle.
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            double dx = ox + x - p.X, dz = oz + z - p.Z, d = Math.Sqrt(dx * dx + dz * dz);
            if (d > 18) continue;
            for (var h = -8; h <= 66; h++)
            {
                var radius = h < 26 ? 7 + Math.Pow(26 - Math.Max(h, 0), 2) / 62.0 : 7 - (h - 26) / 30.0;
                // L'âme est sombre : les brins clairs qui s'enroulent dessus laissent voir des sillons.
                if (d <= radius) chunk.Set(x, g + h, z, Noise.Value3(Seed + 111, (ox + x) * 4, h / 5, (oz + z) * 4, 6) > 44000 ? Block.TroncVoute : Block.TroncSombre);
            }
        }

        foreach (var k in frame.Wood)
        {
            if (Outside(k.X, k.Z, k.R + 1)) continue;
            var r = Math.Max(1, (int)Math.Round(k.R));
            int cx = (int)Math.Round(k.X), cy = (int)Math.Round(k.Y), cz = (int)Math.Round(k.Z);
            Ellipsoid(chunk, ox, oz, cx, cy, cz, r, r, r,
                (bx, by, bz) => k.Root && Noise.Value3(Seed + 112, bx, by, bz, 4) < 15000 ? Block.RacineAncienne : Bark(bx, by, bz));
            // Une racine ne flotte pas, et elle s'enfonce : du bois jusqu'à 5 ou 6 blocs sous le sol, à la place de la terre et de la roche.
            if (!k.Root) continue;
            var ground = HeightAt(cx, cz);
            for (var y = cy - r; y >= ground - 5 - (cx + cz & 1) && y > cy - 30; y--)
                Ellipsoid(chunk, ox, oz, cx, y, cz, Math.Max(1, r * 2 / 3), 1, Math.Max(1, r * 2 / 3), (bx, by, bz) => Bark(bx, by, bz));
        }

        foreach (var t in frame.Leaves)
        {
            if (Outside(t.X, t.Z, t.R + 3)) continue;
            var reach = t.R + 3;
            Ellipsoid(chunk, ox, oz, t.X, t.Y, t.Z, reach, t.Thick + 2, reach, (bx, by, bz) =>
            {
                double ex = (bx - t.X) / (double)t.R, ey = (by - t.Y) / (double)(by < t.Y ? t.Thick * 0.65 : t.Thick), ez = (bz - t.Z) / (double)t.R;
                // Le bord est bosselé par un bruit : des creux et des pointes, jamais une boule.
                var lump = (Noise.Value3(Seed + 104, bx, by, bz, 5) - 32768) / 32768.0 * 1.15;
                var edge = ex * ex + ey * ey + ez * ez + lump;
                if (edge > 1) return null;
                if (edge > 0.72 && Noise.Hash(Seed + 105, bx, by, bz) % 3 == 0) return null;
                if (chunk.Get(bx - ox, by, bz - oz) is not (Block.Air or Block.FeuillageVoute or Block.Feuillage or Block.FeuillageClair or Block.Liane)) return null;
                // Clair sur le dessus de la couronne, sombre dessous et dans les creux.
                var light = (by - t.Y) / (double)t.Thick + (Noise.Value3(Seed + 114, bx, by, bz, 7) - 32768) / 40000.0;
                // L'arbre-monde est d'un vert profond : le clair n'accroche que les sommets.
                return light > 0.75 ? Block.FeuillageClair : light > 0.25 ? Block.Feuillage : Block.FeuillageVoute;
            });
            // Quelques lianes et lanternes sous les bouquets.
            for (var lz = Math.Max(oz, t.Z - t.R); lz <= Math.Min(oz + 15, t.Z + t.R); lz++)
            for (var lx = Math.Max(ox, t.X - t.R); lx <= Math.Min(ox + 15, t.X + t.R); lx++)
            {
                var h = Noise.Hash(Seed + 116, lx, t.Y, lz);
                if (h % 131 != 0 || (lx - t.X) * (lx - t.X) + (lz - t.Z) * (lz - t.Z) > t.R * t.R / 2) continue;
                var length = 3 + (int)((h >> 8) % 9);
                var from = t.Y - t.Thick / 2;
                for (var k = 1; k <= length; k++)
                    if (chunk.Get(lx - ox, from - k, lz - oz) == Block.Air) Set(lx, from - k, lz, Block.Liane);
                if ((h >> 16) % 3 == 0 && chunk.Get(lx - ox, from - length - 1, lz - oz) == Block.Air)
                    Set(lx, from - length - 1, lz, Block.LanternePendante);
            }
        }

        // La salle du cœur, au pied : une entrée au sud, un autel de glyphes.
        Ellipsoid(chunk, ox, oz, p.X, g + 4, p.Z, 7, 5, 7, (x, y, z) => y <= g ? Block.MousseLueur : Block.Air);
        for (var z = p.Z; z <= p.Z + 30; z++)
        for (var x = p.X - 1; x <= p.X + 1; x++)
        for (var y = g + 1; y <= g + 4; y++)
            Set(x, y, z, Block.Air);
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
            Set(p.X + dx, g, p.Z + dz, Block.Glyphe);
        for (var y = g + 1; y <= g + 3; y++) Set(p.X, y, p.Z, y == 3 + g ? Block.Cristal : Block.Glyphe);

        WorldTreeStairs(chunk, ox, oz, p);
        HeartSanctuary(chunk, ox, oz, p);
    }
}
