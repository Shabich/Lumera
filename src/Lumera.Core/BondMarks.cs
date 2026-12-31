using System.Numerics;

namespace Lumera.Core;

/// <summary>Un petit carré lumineux posé sur le corps, avec sa couleur.</summary>
public readonly record struct MarkQuad(Limb Limb, Vector3 A, Vector3 B, Vector3 C, Vector3 D, int Color);

/// <summary>Un pixel du motif sur le bras vu à la première personne : sa face, sa tranche (0 au bout de la main) et sa colonne.</summary>
public readonly record struct ArmMark(int Face, int Along, int Across, int Color);

/// <summary>
/// Les motifs du lien : les mêmes filaments lumineux sur le veilleur et sur sa monture. Turquoise et violet,
/// plus une couleur propre à l'espèce ; ils s'étendent et s'avivent avec la force du lien (1 à 5).
/// </summary>
public static class BondMarks
{
    public const int Turquoise = 0x38E8D0, Violet = 0x9B6CFF;
    /// <summary>Combien de temps dure l'éclair à la création du lien, en secondes.</summary>
    public const double FlashSeconds = 2.5;
    /// <summary>Le bras à la première personne : longueur d'une tranche, et nombre de tranches.</summary>
    public const float ArmStep = 0.011f;
    public const int ArmSlices = 30, ArmColumns = 8;

    public static int SpeciesColor(Species s) => s switch
    {
        Species.FeeDragon => 0xFF9CE0, Species.Drake => 0xFF8A3A, Species.Orque => 0x4AA8FF, Species.Basilic => 0x9CE85A,
        Species.LionAile => 0xFFD65A, Species.RaieNuages => 0xC8E8FF, Species.AigleTonnerre => 0xFFF27A,
        Species.CerfCerisier => 0xFF7EA8, Species.OursRuche => 0xFFB830, Species.LoupGivre => 0xA8F0FF,
        Species.BelierRoc => 0xE8A468, Species.PanthereLiane => 0x6AF07A, Species.TortueMarine => 0x7CFFB0,
        Species.RaieManteau => 0x6A8CFF, Species.DauphinComete => 0xFFF2FA, Species.HomardForteresse => 0xFF6A5A,
        Species.TortueMontagne => 0xC8F060, _ => 0xC8FFF4,
    };

    /// <summary>L'opacité des motifs : discrets le jour (day = 1), bien visibles la nuit, et plus vifs avec le lien.</summary>
    public static float Opacity(int level, float day, double sinceBond)
    {
        if (level <= 0) return 0;
        var night = 0.55f + 0.1f * (Math.Min(level, 5) - 1);
        var calm = night * (1 - 0.6f * Math.Clamp(day, 0, 1));
        var flash = Flash(sinceBond);
        return calm + (1 - calm) * flash;
    }

    /// <summary>L'éclair : 1 au moment du lien, puis il retombe.</summary>
    public static float Flash(double sinceBond)
    {
        if (sinceBond < 0 || sinceBond >= FlashSeconds) return 0;
        var left = (float)(1 - sinceBond / FlashSeconds);
        return left * left;
    }

    /// <summary>La longueur du filament principal, de 0 à 1.</summary>
    private static float Reach(int level) => 0.28f + 0.16f * (level - 1);

    /// <summary>Les motifs sur la bête : les flancs et les pattes avant d'abord, puis les pattes arrière, la tête, la queue et les ailes.</summary>
    public static List<MarkQuad> OnMount(CreatureModel model, int level)
    {
        var marks = new List<MarkQuad>();
        if (level <= 0) return marks;
        level = Math.Min(level, 5);
        var accent = SpeciesColor(model.Species);
        var body = model.Triangles.Where(t => t.Limb == Limb.Body).ToList();
        if (body.Count == 0) return marks;
        var (min, max) = Bounds(body);
        // La taille d'un pixel du motif suit celle de la bête.
        var cell = Math.Max(1f / 32, (max.Z - min.Z) / 48);

        Flank(marks, Limb.Body, body, cell, level, accent);
        foreach (var group in model.Triangles.GroupBy(t => t.Limb))
        {
            var limb = group.Key;
            var reach = limb switch
            {
                // Les pattes avant dès le début : des ailes repliées peuvent cacher les flancs.
                Limb.LegFL or Limb.LegFR => 0.35f + 0.14f * (level - 1),
                Limb.LegBL or Limb.LegBR when level >= 3 => 0.4f + 0.2f * (level - 3),
                Limb.Head when level >= 2 => 0.2f * level,
                Limb.Tail when level >= 4 => 0.3f * (level - 3),
                Limb.WingL or Limb.WingR when level >= 5 => 0.8f,
                _ => 0f,
            };
            if (reach > 0) Line(marks, limb, group.ToList(), cell, reach, accent);
        }
        return marks;
    }

    /// <summary>Les mêmes motifs sur les bras du veilleur, quand on le voit en selle.</summary>
    public static List<MarkQuad> OnRider(CreatureModel model, Species mount, int level)
    {
        var marks = new List<MarkQuad>();
        if (level <= 0) return marks;
        foreach (var limb in (Limb[])[Limb.ArmL, Limb.ArmR])
        {
            var arm = model.Triangles.Where(t => t.Limb == limb).ToList();
            if (arm.Count > 0) Line(marks, limb, arm, 1f / 32, Reach(Math.Min(level, 5)), SpeciesColor(mount));
        }
        return marks;
    }

    /// <summary>
    /// Les motifs sur le bras à la première personne : un filament qui serpente depuis la main et remonte
    /// d'autant plus haut que le lien est fort, sur les quatre faces longues.
    /// </summary>
    public static List<ArmMark> OnArm(Species mount, int level)
    {
        var marks = new List<ArmMark>();
        if (level <= 0) return marks;
        level = Math.Min(level, 5);
        var accent = SpeciesColor(mount);
        var length = 6 + 5 * level;
        ReadOnlySpan<int> snake = [3, 3, 4, 4, 5, 5, 4, 4, 3, 2, 2, 3];
        for (var face = 0; face < 4; face++)
        for (var i = 0; i < length && i < ArmSlices; i++)
        {
            var column = snake[(i + face * 3) % snake.Length];
            var color = i % 7 == 3 ? accent : i < ArmSlices / 2 ? Turquoise : Violet;
            marks.Add(new(face, i, column, color));
            // Des bourgeons de la couleur de l'espèce, à partir du deuxième cran.
            if (level >= 2 && i % 7 == 3) marks.Add(new(face, i, column < 4 ? column - 1 : column + 1, accent));
            if (level >= 4 && i % 7 == 6) marks.Add(new(face, i, column < 4 ? column + 2 : column - 2, Violet));
        }
        return marks;
    }

    private static (Vector3 Min, Vector3 Max) Bounds(List<Tri> tris)
    {
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (var t in tris)
        {
            min = Vector3.Min(min, Vector3.Min(t.A, Vector3.Min(t.B, t.C)));
            max = Vector3.Max(max, Vector3.Max(t.A, Vector3.Max(t.B, t.C)));
        }
        return (min, max);
    }

    /// <summary>
    /// La surface d'un membre vue de côté (ou de dessus s'il est plat comme une raie). Les repères vont
    /// de 0 à 1 : s de l'avant vers l'arrière, t du bas vers le haut.
    /// </summary>
    private sealed class Surface
    {
        private readonly List<Tri> _tris;
        private readonly Vector3 _min, _max;
        private readonly float _cell;
        public readonly bool Flat;
        public readonly int Columns, Rows;

        public Surface(List<Tri> tris, float cell)
        {
            (_tris, _cell) = (tris, cell);
            (_min, _max) = Bounds(tris);
            var size = _max - _min;
            Flat = size.X > 1.8f * size.Y;
            if (!Flat)
            {
                // La hauteur du flanc est celle de la partie large : un aileron ou des épines ne comptent pas.
                var middle = (_min.X + _max.X) / 2;
                var core = tris.SelectMany(t => (Vector3[])[t.A, t.B, t.C]).Where(p => MathF.Abs(p.X - middle) >= size.X * 0.25f).ToList();
                (_min.Y, _max.Y) = (core.Min(p => p.Y), core.Max(p => p.Y));
                size = _max - _min;
            }
            Columns = Math.Max(1, (int)MathF.Ceiling(size.Z / cell));
            Rows = Math.Max(1, (int)MathF.Ceiling((Flat ? size.X : size.Y) / cell));
        }

        private static float U(Vector3 p) => p.Z;
        private float V(Vector3 p) => Flat ? p.X : p.Y;

        /// <summary>Pose un pixel sur la peau ; rien si le rayon passe à côté du membre.</summary>
        public void Put(List<MarkQuad> marks, Limb limb, int column, int row, int side, int color)
        {
            var u = _min.Z + (column + 0.5f) * _cell;
            var v = (Flat ? _min.X : _min.Y) + (row + 0.5f) * _cell;
            var sign = Flat ? 1 : side;
            var best = float.MinValue;
            foreach (var t in _tris)
            {
                float au = U(t.A), av = V(t.A), bu = U(t.B) - au, bv = V(t.B) - av, cu = U(t.C) - au, cv = V(t.C) - av;
                var det = bu * cv - bv * cu;
                if (MathF.Abs(det) < 1e-8f) continue;
                var p = ((u - au) * cv - (v - av) * cu) / det;
                var q = (bu * (v - av) - bv * (u - au)) / det;
                if (p < -1e-4f || q < -1e-4f || p + q > 1.0001f) continue;
                var at = t.A + (t.B - t.A) * p + (t.C - t.A) * q;
                best = MathF.Max(best, sign * (Flat ? at.Y : at.X));
            }
            if (best == float.MinValue) return;
            // Juste au-dessus de la peau, pour ne pas s'y mêler.
            var depth = sign * (best + Math.Max(0.006f, _cell * 0.15f));
            var h = _cell / 2;
            Vector3 Point(float du, float dv) => Flat ? new(v + dv, depth, u + du) : new(depth, v + dv, u + du);
            marks.Add(new(limb, Point(-h, -h), Point(h, -h), Point(h, h), Point(-h, h), color));
        }
    }

    /// <summary>Les flancs : un filament qui ondule vers l'arrière, des ramilles et des nœuds de la couleur de l'espèce.</summary>
    private static void Flank(List<MarkQuad> marks, Limb limb, List<Tri> tris, float cell, int level, int accent)
    {
        var surface = new Surface(tris, cell);
        var cells = new Dictionary<(int, int), int>();
        void Dot(float s, float t, int color)
        {
            var at = ((int)Math.Clamp(s * surface.Columns, 0, surface.Columns - 1), (int)Math.Clamp(t * surface.Rows, 0, surface.Rows - 1));
            cells[at] = color;
        }
        static float Wave(float s) => 0.55f + 0.13f * MathF.Sin(s * 9);

        var end = 0.1f + Reach(level);
        var steps = surface.Columns * 3;
        for (var i = 0; i <= steps; i++)
        {
            var s = 0.1f + 0.8f * i / steps;
            if (s <= end) Dot(s, Wave(s), s < 0.5f ? Turquoise : Violet);
        }
        // Les ramilles descendent vers l'arrière, une de plus à chaque cran.
        ReadOnlySpan<float> roots = [0.18f, 0.4f, 0.6f, 0.78f];
        for (var b = 0; b < Math.Min(level - 1, roots.Length); b++)
        {
            var root = roots[b];
            var up = b % 2 == 0 ? -1 : 1;
            for (var i = 0; i <= surface.Rows; i++)
            {
                var k = (float)i / surface.Rows * 0.26f;
                Dot(root + k * 0.55f, Wave(root) + up * k, Violet);
            }
            Dot(root + 0.26f * 0.55f, Wave(root) + up * 0.26f, accent);
        }
        // Les nœuds : un petit losange à la naissance de chaque ramille.
        for (var b = 0; b < Math.Min(level, roots.Length); b++)
        {
            float s = roots[b], t = Wave(s), ds = 1f / surface.Columns, dt = 1f / surface.Rows;
            foreach (var (x, y) in (ReadOnlySpan<(int, int)>)[(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)])
                Dot(s + x * ds, t + y * dt, accent);
        }
        foreach (var side in (int[])[-1, 1])
        {
            // Vue de dessus, les deux moitiés du dos se peignent d'un seul coup.
            if (surface.Flat && side > 0) break;
            foreach (var ((column, row), color) in cells) surface.Put(marks, limb, column, row, side, color);
        }
    }

    /// <summary>Un seul filament le long d'un membre : vers le bas d'une patte ou d'un bras, vers l'arrière sinon.</summary>
    private static void Line(List<MarkQuad> marks, Limb limb, List<Tri> tris, float cell, float reach, int accent)
    {
        var surface = new Surface(tris, cell);
        var (min, max) = Bounds(tris);
        var size = max - min;
        var upright = !surface.Flat && size.Y > size.Z;
        var along = upright ? surface.Rows : surface.Columns;
        var across = upright ? surface.Columns : surface.Rows;
        var count = Math.Max(1, (int)MathF.Round(along * Math.Min(1, reach)));
        // Le flanc tourné vers l'extérieur ; les deux pour la tête et la queue, au milieu.
        var middle = (min.X + max.X) / 2;
        int[] sides = surface.Flat ? [1] : MathF.Abs(middle) < 0.03f ? [-1, 1] : [Math.Sign(middle)];
        foreach (var side in sides)
        for (var i = 0; i < count; i++)
        {
            var a = upright ? along - 1 - i : i;
            var b = Math.Clamp(across / 2 + (i % 6 is 2 or 3 or 4 ? 1 : 0), 0, across - 1);
            var color = i % 7 == 3 ? accent : i < along / 2 ? Turquoise : Violet;
            surface.Put(marks, limb, upright ? b : a, upright ? a : b, side, color);
        }
    }
}
