namespace Lumera.Core;

/// <summary>
/// La Mère et ce qui l'entoure. Tout se mesure en « têtes » : la sienne fait 11 blocs. Des hanches au sommet
/// du crâne : un peu moins de quatre têtes ; les épaules une tête trois quarts ; le bras 1,4 ; l'avant-bras
/// 1,1 ; la main trois quarts.
/// </summary>
internal sealed partial class OumeDrawing
{
    private const int Head = 11;
    /// <summary>Le dessus du socle de lotus, où commencent ses hanches ; le sommet de son crâne.</summary>
    private const int Hips = 7, Crown = Hips + Head * 37 / 10;
    private const int Chin = Crown - Head + 1;

    private static Block Skin(int x, int y, int z) => K(Ciel, "Pierre polie");

    private static Block Robe(int x, int y, int z) =>
        Roll(x, y, z, 4) < 5 ? K(Lacs, "Pierre polie") : K(Lacs, "Grandes dalles");

    /// <summary>Le voile bleu des eaux profondes, et les cheveux sombres.</summary>
    private static Block Veil(int x, int y, int z) => K(Lacs, "Étoffe");

    private static Block Hair() => K(Veilleurs, "Lambris");

    /// <summary>Un membre : un fuseau arrondi d'un point à un autre.</summary>
    private void Limb((double X, double Y, double Z) a, (double X, double Y, double Z) b, double ra, double rb,
        Func<int, int, int, double, Block> block)
    {
        var most = Math.Max(ra, rb) + 1;
        double dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, length = dx * dx + dy * dy + dz * dz;
        for (var y = (int)Math.Floor(Math.Min(a.Y, b.Y) - most); y <= (int)Math.Ceiling(Math.Max(a.Y, b.Y) + most); y++)
        for (var z = (int)Math.Floor(Math.Min(a.Z, b.Z) - most); z <= (int)Math.Ceiling(Math.Max(a.Z, b.Z) + most); z++)
        for (var x = (int)Math.Floor(Math.Min(a.X, b.X) - most); x <= (int)Math.Ceiling(Math.Max(a.X, b.X) + most); x++)
        {
            var t = Math.Clamp(((x - a.X) * dx + (y - a.Y) * dy + (z - a.Z) * dz) / length, 0, 1);
            var r = ra + (rb - ra) * t;
            if (Sq(x - a.X - dx * t) + Sq(y - a.Y - dy * t) + Sq(z - a.Z - dz * t) <= r * r)
                Set(x, y, z, block(x, y, z, t));
        }
    }

    private static double Curve(double y, ReadOnlySpan<(double Y, double V)> points)
    {
        if (y <= points[0].Y) return points[0].V;
        for (var i = 1; i < points.Length; i++)
            if (y <= points[i].Y)
                return points[i - 1].V + (points[i].V - points[i - 1].V) * (y - points[i - 1].Y) / (points[i].Y - points[i - 1].Y);
        return points[^1].V;
    }

    private void Statue()
    {
        const int Z = StatueZ;
        // Le corps : hanches, taille fine, poitrine, épaules tombantes.
        for (var y = Hips; y <= 34; y++)
        {
            var half = Curve(y, [(Hips, 8.4), (11, 7.4), (17, 5.3), (24, 6.8), (29, 8.6), (31, 8.8), (33, 6.4), (34, 3.5)]);
            var deep = Curve(y, [(Hips, 7), (11, 5.6), (17, 3.8), (25, 5), (30, 4.2), (34, 2.8)]);
            for (var z = -9; z <= 9; z++)
            for (var x = -10; x <= 10; x++)
            {
                double u = x / half, v = z / deep;
                if (u * u + v * v * v * v > 1 && u * u + v * v > 1) continue;
                var a = Math.Abs(x);
                // La ceinture haute et le col en V, bordés d'or ; des plis dans la jupe.
                var collar = y is >= 30 and <= 34 && z > 0 && a == y - 30;
                var b = y is 20 or 22 ? Gold() : y == 21 ? K(Lacs, "Mosaïque") : collar ? Gold()
                    : y >= 31 && z > 0 && a < y - 30 ? Skin(x, y, z)
                    : y < 20 && z > 0 && x % 3 == 0 && a > 0 ? K(Brume, "Pierre polie")
                    : Robe(x, y, z);
                Set(x, y, Z + z, b);
            }
        }
        // Le cou.
        Volume(-3, 3, 33, Chin + 1, Z - 3, Z + 3, (x, _, z) => x * x + Sq(z - Z) <= 3, Skin);

        foreach (var s in (int[])[-1, 1])
        {
            // L'épaule ronde, le bras le long du corps, le coude à la taille, l'avant-bras qui revient devant.
            (double, double, double) shoulder = (s * 7.6, 30, Z), elbow = (s * 10.6, 17, Z + 2), wrist = (s * 4.6, 21.4, Z + 9);
            // Le manteau bleu couvre les épaules et les bras : ils se détachent de la robe claire.
            Limb(shoulder, elbow, 2.6, 2.1, (x, y, z, t) => t is > 0.88 ? Gold() : Veil(x, y, z));
            Limb(elbow, wrist, 2.3, 1.2, (x, y, z, t) => t < 0.78 ? (t > 0.66 ? Gold() : Veil(x, y, z)) : Skin(x, y, z));
            // La manche qui tombe du coude.
            for (var y = 9; y <= 16; y++)
            for (var z = 0; z <= 3; z++)
                Set(s * (y < 12 ? 10 : 11), y, Z + z, y == 9 ? Gold() : Veil(s * 11, y, z));
            // La main, fine, ouverte sous la vasque : la paume puis des doigts serrés, le pouce levé.
            for (var z = 9; z <= 12; z++)
            for (var a = 3; a <= 4; a++)
                Set(s * a, 21, Z + z, Skin(a, 21, z));
            foreach (var z in (int[])[10, 11, 12])
            {
                Set(s * 2, 21, Z + z, Skin(2, 21, z));
                Set(s, 21, Z + z, K(Ciel, "Dalle (pierre polie)", 1));
            }
            Set(s * 4, 22, Z + 10, Skin(4, 22, 10));
            Set(s * 4, 23, Z + 10, K(Ciel, "Dalle (pierre polie)"));
        }

        Bowl();
        HeadAndVeil();
        Halo();
        Smooth(-13, 13, Hips, Crown + 3, Z - 9, Z + 4);
        Face();
    }

    /// <summary>La vasque en fleur qu'elle tient sur son cœur, et l'eau qui s'en déverse dans le lac.</summary>
    private void Bowl()
    {
        const int Z = StatueZ + 12;
        Round(0, Z, 0, 2.3, 22, 22, (_, _, _) => K(Mer, "Pierre polie"));
        Round(0, Z, 2.3, 3.6, 23, 23, (_, _, _) => K(Mer, "Pierre polie"));
        Round(0, Z, 0, 2.3, 23, 23, Block.Eau);
        Round(0, Z, 3.0, 4.4, 24, 24, (x, _, z) => (x + z) % 2 == 0 ? K(Vallees, "Escalier (pierre polie)", x > 2 ? West : x < -2 ? East : z > Z ? North : South)
            : K(Mer, "Pierre polie"));
        Round(0, Z, 0, 3.0, 24, 24, Block.Air);
        // Le bec : l'eau déborde au sud et tombe jusqu'au lac.
        Box(-1, 1, 24, 24, Z + 3, Z + 4, Block.Air);
        Box(-1, 1, 22, 22, Z + 3, Z + 3, K(Mer, "Pierre polie"));
        Box(-1, 1, 23, 23, Z + 2, Z + 4, Block.Eau);
        Box(-1, 1, -1, 22, Z + 4, Z + 4, Block.Eau);
        Set(0, 25, Z, K(Lacs, "Grappe de cristaux"));
        Set(0, 24, Z, K(Lacs, "Lanterne suspendue"));
    }

    private static bool Skull(int x, int y, int z)
    {
        // Un visage ovale : le bas se resserre vers un menton doux.
        var taper = y < Crown - 6 ? 1 - (Crown - 6 - y) * 0.055 : 1;
        return Sq(x / (4.35 * taper)) + Sq((y - (Crown - 5.0)) / 5.6) + Sq((z - StatueZ - 0.3) / (4.4 * (0.5 + taper / 2))) <= 1;
    }

    private void HeadAndVeil()
    {
        const int Z = StatueZ;
        Volume(-5, 5, Chin, Crown, Z - 5, Z + 6, Skull, Skin);
        // Le voile : il coiffe la tête, encadre le visage et tombe en s'évasant dans le dos.
        for (var y = 14; y <= Crown + 1; y++)
        {
            var half = Curve(y, [(14, 8.6), (24, 8.4), (31, 7.6), (36, 6.4), (Crown - 5, 6.6), (Crown - 1, 5.2), (Crown + 1, 2.6)]);
            var back = Curve(y, [(14, 8), (31, 6), (37, 5.6), (Crown - 5, 5.8), (Crown + 1, 3)]);
            var front = y >= Crown - 2 ? Curve(y, [(Crown - 2, 3.6), (Crown + 1, 1.5)]) : y >= 33 ? 1.6 : -2;
            for (var z = -(int)back - 1; z <= (int)Math.Ceiling(front); z++)
            for (var x = -(int)half - 1; x <= (int)half + 1; x++)
            {
                if (z > front || Sq(x / half) + Sq(z / back) > 1.08 || Skull(x, y, Z + z)) continue;
                // Sous les épaules, le voile n'est qu'une nappe dans le dos.
                if (y < 32 && !Free(x, y, Z + z)) continue;
                if (y < 32 && z > -2) continue;
                Set(x, y, Z + z, y == 14 ? Gold() : Veil(x, y, z));
            }
        }
        // Les cheveux partagés au milieu : ils encadrent le front et descendent le long des joues.
        for (var x = -5; x <= 5; x++)
        for (var y = Crown - 8; y <= Crown; y++)
        {
            var side = Math.Abs(x);
            var line = side <= 1 ? Crown - 1 : side == 2 ? Crown - 2 : side == 3 ? Crown - 3 : Crown - 8;
            if (y < line) continue;
            for (var z = 6; z >= 0; z--)
                if (Skull(x, y, Z + z))
                {
                    Set(x, y, Z + z, Hair());
                    break;
                }
        }
        // Le diadème de lotus.
        for (var x = -2; x <= 2; x++) Set(x, Crown, Z + 3 - Math.Abs(x) / 2, Gold());
        foreach (var (x, tall) in ((int, int)[])[(0, 3), (-2, 2), (2, 2)])
        {
            for (var k = 1; k < tall; k++) Set(x, Crown + k, Z + 2, K(Mer, "Pierre polie"));
            Set(x, Crown + tall, Z + 2, K(Vallees, "Dalle (pierre polie)"));
        }
        Set(0, Crown + 1, Z + 3, K(Lacs, "Grappe de cristaux"));
    }

    /// <summary>Un grand anneau de vitrail derrière la tête, porté par ses rayons.</summary>
    private void Halo()
    {
        const int Z = StatueZ - 6, Cy = Crown - 4;
        for (var y = Cy - 11; y <= Cy + 11; y++)
        for (var x = -11; x <= 11; x++)
        {
            var d = Math.Sqrt(x * x + Sq(y - Cy));
            var (a, b) = (Math.Abs(x), Math.Abs(y - Cy));
            var ray = a == 0 || b == 0 || a == b;
            if (d is >= 8.6 and < 9.7) Set(x, y, Z, Gold());
            else if (d is >= 9.7 and < 10.8 && (ray || (a + b) % 4 == 0)) Set(x, y, Z, K(Lacs, "Lambris"));
            else if (d is >= 7.4 and < 8.6) Set(x, y, Z, K(Lacs, "Vitrail"));
            else if (ray && d < 7.4 && Free(x, y, Z)) Set(x, y, Z, K(Lacs, "Pierre gravée"));
        }
    }

    /// <summary>La case la plus en avant du visage.</summary>
    private static int FaceZ(int x, int y)
    {
        for (var z = StatueZ + 7; z > StatueZ - 5; z--)
            if (Skull(x, y, z)) return z;
        return StatueZ;
    }

    private void Face()
    {
        const int Eyes = Crown - 5;
        foreach (var s in (int[])[-1, 1])
        {
            // La paupière baissée : une demi-dalle devant une ombre, qui ne laisse qu'un trait sombre.
            var lid = FaceZ(s * 2, Eyes);
            Set(s * 2, Eyes, lid, K(Ciel, "Dalle (pierre polie)", 1));
            Set(s * 2, Eyes, lid - 1, K(Fonds, "Pierre polie"));
            // L'arcade, fine.
            for (var a = 1; a <= 3; a++)
                Set(s * a, Eyes + 1, FaceZ(s * a, Eyes + 1) + (a == 2 ? 1 : 0), a == 2 ? K(Ciel, "Dalle (pierre polie)", 1) : Skin(a, Eyes, 0));
        }
        // Le nez droit et discret, la bouche calme.
        var nose = FaceZ(0, Eyes - 1) + 1;
        Set(0, Eyes, nose - 1, Skin(0, Eyes, 0));
        Set(0, Eyes - 1, nose, K(Ciel, "Escalier (pierre polie)", North));
        for (var x = -1; x <= 1; x++)
            Set(x, Eyes - 3, FaceZ(x, Eyes - 3), K(Vallees, "Dalle (pierre polie)", x == 0 ? 0 : 1));
    }

    /// <summary>Les gradins deviennent des pans : des dalles et des escaliers sur les arêtes.</summary>
    private void Smooth(int x0, int x1, int y0, int y1, int z0, int z1)
    {
        bool Open(int x, int y, int z) => _c[x, y, z] is Keep or (ushort)Block.Air;
        var changes = new List<(int X, int Y, int Z, Block B)>();
        ReadOnlySpan<(int X, int Z, int High)> sides = [(0, 1, North), (1, 0, West), (0, -1, South), (-1, 0, East)];
        for (var y = y0; y <= y1; y++)
        for (var z = z0; z <= z1; z++)
        for (var x = x0; x <= x1; x++)
        {
            var id = (int)_c[x, y, z];
            if (id < Kit.FirstId || id == Keep || !Blocks.IsOpaque((Block)id)) continue;
            var family = (id - Kit.FirstId) / Kit.PerFamily;
            var name = Blocks.Get((Block)id).Name;
            if (name.StartsWith("Frise", StringComparison.Ordinal) || name.StartsWith("Pierre gravée", StringComparison.Ordinal)) continue;
            var matter = name.StartsWith("Tuiles", StringComparison.Ordinal) ? "tuiles" : "pierre polie";
            var up = Open(x, y + 1, z);
            var down = Open(x, y - 1, z);
            if (up == down) continue;
            var open = 0;
            var high = -1;
            foreach (var (dx, dz, h) in sides)
                if (Open(x + dx, y, z + dz))
                {
                    open++;
                    if (!Open(x - dx, y, z - dz)) high = h;
                }
            if (up && open >= 3) changes.Add((x, y, z, K(family, $"Dalle ({matter})")));
            else if (high >= 0) changes.Add((x, y, z, K(family, $"Escalier ({matter})", high + (down ? 4 : 0))));
        }
        foreach (var (x, y, z, b) in changes) Set(x, y, z, b);
    }
}
