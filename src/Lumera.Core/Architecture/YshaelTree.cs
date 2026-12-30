namespace Lumera.Core;

/// <summary>L'arbre lui-même : le fût cannelé, son écorce, les branches, la couronne et les lanternes.</summary>
internal static partial class YshaelDrawing
{
    private static double Curve(double y, ReadOnlySpan<(double Y, double R)> points)
    {
        if (y <= points[0].Y) return points[0].R;
        for (var i = 1; i < points.Length; i++)
            if (y <= points[i].Y)
                return points[i - 1].R + (points[i].R - points[i - 1].R) * (y - points[i - 1].Y) / (points[i].Y - points[i - 1].Y);
        return points[^1].R;
    }

    /// <summary>Le rayon de l'écorce : évasé au pied, puis de plus en plus fin.</summary>
    public static double Outer(double y) => Curve(y, [(0, 20.5), (4, 18.6), (10, 17.4), (18, 16.6), (40, 14.2), (64, 12), (74, 10.5), (84, 6)]);

    /// <summary>Le rayon du creux.</summary>
    public static double Inner(double y) => Curve(y, [(0, 15.5), (8, 14.5), (16, 13.2), (40, 11), (64, 9.2), (72, 8)]);

    /// <summary>Les neuf contreforts du fût, dans le prolongement des racines.</summary>
    private static double Ridge(int x, int z)
    {
        var d = Math.Sqrt(x * x + z * z);
        if (d < 1) return 0;
        var best = -1.0;
        foreach (var (dx, dz) in Nine) best = Math.Max(best, (x * dx + z * dz) / d);
        return Math.Clamp((best - 0.94) / 0.06, 0, 1);
    }

    private static Block Bark(int x, int y, int z)
    {
        // Des veines verticales : le bois clair, sombre, et la mousse au pied.
        var vein = Noise.Value3(Seed + 1, x * 3, y / 3, z * 3, 7);
        if (y < 14 && Noise.Value3(Seed + 2, x, y, z, 5) > 46000 - y * 200 && vein > 30000) return Block.Mousse;
        // De longues coulées de mousse grimpent en spirale.
        if (Noise.Value3(Seed + 4, x + y / 3, y / 4, z - y / 5, 8) > 51500) return Block.FeuillageVoute;
        return vein < 17000 ? Block.TroncSombre : vein > 50000 ? Block.RacineAncienne : Block.TroncVoute;
    }

    private static void Trunk(Pen p)
    {
        for (var y = -1; y <= 84; y++)
        for (var z = -26; z <= 26; z++)
        for (var x = -26; x <= 26; x++)
        {
            var d = Math.Sqrt(x * x + z * z);
            var ridge = Ridge(x, z);
            var r = Outer(y) + ridge * (y < 8 ? 3.4 - y * 0.2 : 1.6) - 0.6
                    + (Noise.Value3(Seed + 3, x, y, z, 6) - 32768) / 40000.0;
            if (d <= r) p.Set(x, y, z, Bark(x, y, z));
        }
        // Deux cordes sacrées tressées nouées autour du fût, et leurs pompons.
        foreach (var level in (int[])[19, 51])
            for (var z = -20; z <= 20; z++)
            for (var x = -20; x <= 20; x++)
            {
                var d = Math.Sqrt(x * x + z * z);
                var r = Outer(level) + Ridge(x, z) * 1.6;
                if (d > r + 0.9 || d <= r - 1.1 || p.Empty(x, level, z)) continue;
                p.Set(x, level, z, (x + z + 80) % 3 == 0 ? K(Pres, "Étoffe") : K(Canyon, "Étoffe brodée"));
                if ((x * 3 + z * 5 + 400) % 13 == 0 && d > r)
                {
                    if (!p.Empty(x, level - 1, z)) p.Set(x, level - 1, z, K(Pres, "Étoffe"));
                    if (!p.Empty(x, level - 2, z)) p.Set(x, level - 2, z, K(Canyon, "Étoffe"));
                }
            }
    }

    private static Block Leaves(int x, int y, int z)
    {
        var tint = Noise.Value3(Seed + 5, x, y, z, 9);
        return tint > 47000 ? Block.FeuillageDore : tint < 14500 ? Block.FeuillageRose : Block.FeuillageVoute;
    }

    /// <summary>Une touffe de feuillage aplatie, au bord dentelé, qui n'écrase jamais le bois.</summary>
    private static void Clump(Pen p, double cx, double cy, double cz, double r, double tall)
    {
        p.Ball(cx, cy, cz, r, tall, r, (x, y, z) =>
        {
            var d = Sq((x - cx) / r) + Sq((y - cy) / tall) + Sq((z - cz) / r);
            if (d > 0.6 && Roll(x, y, z, 6) < 30) return null;
            return p.Empty(x, y, z) ? Leaves(x, y, z) : null;
        });
        // Quelques lianes et fruits-lanternes sous la touffe.
        for (var z = (int)(cz - r); z <= (int)(cz + r); z++)
        for (var x = (int)(cx - r); x <= (int)(cx + r); x++)
        {
            if (Roll(x, (int)cy, z, 7) >= 5) continue;
            var y = (int)(cy - tall) - 1;
            while (y <= cy && p.Empty(x, y, z)) y++;
            if (y > cy) continue;
            var length = 2 + Roll(x, y, z, 8) % 6;
            var k = 1;
            for (; k <= length && p.Empty(x, y - k, z); k++) p.Set(x, y - k, z, Block.Liane);
            if (Roll(x, y, z, 9) < 40 && p.Empty(x, y - k, z)) p.Set(x, y - k, z, Block.LanternePendante);
        }
    }

    /// <summary>Le bout de chacune des neuf branches à lanterne, de bas en haut en spirale.</summary>
    private static (int X, int Y, int Z, int Way) LanternTip(int i)
    {
        // Devant, les lanternes sont hautes : rien ne cache la renarde.
        ReadOnlySpan<int> ways = [6, 4, 1, 5, 2, 7, 3, 8, 0];
        var way = ways[i];
        var y = 22 + i * 6;
        var reach = Outer(y) + 13 - i * 0.25;
        var (dx, dz) = Nine[way];
        return ((int)Math.Round(dx * reach), y, (int)Math.Round(dz * reach), way);
    }

    /// <summary>Le bois des branches : il ne rentre jamais dans le creux.</summary>
    private static Block? Limb(int x, int y, int z) =>
        y is > 0 and <= TrunkTop && Math.Sqrt(x * x + z * z) <= Inner(y) + 1.2 ? null : Bark(x, y, z);

    private static void Branches(Pen p)
    {
        for (var i = 0; i < 9; i++)
        {
            var (x, y, z, way) = LanternTip(i);
            var (dx, dz) = Nine[way];
            var from = (X: dx * (Outer(y) - 3), Y: y - 7.0, Z: dz * (Outer(y) - 3));
            var elbow = (X: dx * (Outer(y) + 4), Y: y + 0.0, Z: dz * (Outer(y) + 4));
            p.Limb(from, elbow, 2.8, 1.8, Limb);
            p.Limb(elbow, (x, y + 0.5, z), 1.8, 1.1, Limb);
            // La feuille au-dessus, la lanterne en dessous.
            Clump(p, x + dx * 1.5, y + 3, z + dz * 1.5, 5.5, 2.8);
        }
    }

    private static void Crown(Pen p)
    {
        // Les maîtresses branches qui s'ouvrent en haut du fût.
        for (var i = 0; i < 9; i++)
        {
            var (dx, dz) = Nine[i];
            var high = i % 2 == 0 ? 84 : 78;
            var far = i % 2 == 0 ? 19.0 : 27.0;
            var elbow = (X: dx * far * 0.55, Y: high - 4.0, Z: dz * far * 0.55);
            p.Limb((dx * 6, 68, dz * 6), elbow, 3.2, 2.2, (x, y, z) => Bark(x, y, z));
            p.Limb(elbow, (dx * far, high, dz * far), 2.2, 1.2, (x, y, z) => Bark(x, y, z));
            Clump(p, dx * far, high + 2, dz * far, i % 2 == 0 ? 11 : 10, i % 2 == 0 ? 6 : 5);
        }
        p.Limb((0, 80, 0), (0, 92, 0), 4, 1.5, (x, y, z) => Bark(x, y, z));
        Clump(p, 0, 90, 0, 17, 8);
        Clump(p, 0, 97, 0, 9, 5);
    }

    /// <summary>Les neuf paliers de petites lanternes autour de l'écorce.</summary>
    private static void TierLanterns(Pen p)
    {
        for (var tier = 0; tier < 8; tier++)
        {
            var y = 13 + tier * Tier;
            for (var i = tier % 2; i < 9; i += 2)
            {
                var (dx, dz) = Nine[i];
                // On part du creux vers dehors jusqu'à la fin de l'écorce.
                var d = Inner(y) + 1;
                while (d < 30 && !p.Empty((int)Math.Round(dx * d), y, (int)Math.Round(dz * d))) d++;
                int x = (int)Math.Round(dx * d), z = (int)Math.Round(dz * d);
                int x2 = (int)Math.Round(dx * (d + 1)), z2 = (int)Math.Round(dz * (d + 1));
                if (!p.Empty(x2, y, z2) || !p.Empty(x2, y - 1, z2)) continue;
                // La patère avance d'équerre : elle tient au fût même en biais.
                int bx = (int)Math.Round(dx * (d - 1)), bz = (int)Math.Round(dz * (d - 1));
                p.Set(x, y, bz, Block.TroncSombre);
                p.Set(x, y, z, Block.TroncSombre);
                p.Set(x2, y, z, Block.TroncSombre);
                p.Set(x2, y, z2, Block.TroncSombre);
                p.Set(x2, y - 1, z2, K(Canyon, "Lanterne suspendue"));
            }
        }
    }

    /// <summary>Une grande lanterne de papier : sept de haut, sept de large, ronde, coiffée de bois sombre.</summary>
    private static void GreatLantern(Pen p, int x, int top, int z, int rows = 7)
    {
        for (var k = 0; k < rows; k++)
        {
            var y = top - k;
            var radius = k == 0 || k == rows - 1 ? 1.5 : k == 1 || k == rows - 2 ? 2.6 : 3.3;
            for (var dz = -3; dz <= 3; dz++)
            for (var dx = -3; dx <= 3; dx++)
            {
                if (dx * dx + dz * dz > radius * radius) continue;
                var cap = k == 0 || k == rows - 1;
                // Les nervures de bambou, aux quatre points cardinaux.
                var rib = !cap && (dx == 0 || dz == 0) && Math.Abs(dx) + Math.Abs(dz) >= radius - 0.7;
                p.Set(x + dx, y, z + dz, cap ? K(Fonds, "Pierre polie") : rib ? K(Fonds, "Étoffe")
                    : k == rows / 2 ? K(Canyon, "Vitrail") : k == rows / 2 - 1 || k == rows / 2 + 1 ? K(Canyon, "Étoffe") : K(Canyon, "Étoffe brodée"));
            }
        }
        // La flamme, au cœur.
        p.Set(x, top - rows / 2, z, Block.AmbreBraise);
        p.Set(x, top - rows, z, K(Vallees, "Treillis"));
        p.Set(x, top - rows - 1, z, K(Canyon, "Lanterne suspendue"));
    }

    private static void GreatLanterns(Pen p)
    {
        for (var i = 0; i < 9; i++)
        {
            var (x, y, z, _) = LanternTip(i);
            // Le nœud au bout de la branche, puis la chaîne.
            p.Set(x, y + 1, z, Block.TroncSombre);
            p.Set(x, y, z, Block.TroncSombre);
            p.Set(x, y - 1, z, K(Vallees, "Treillis"));
            p.Set(x, y - 2, z, K(Vallees, "Treillis"));
            GreatLantern(p, x, y - 3, z);
        }
    }
}
