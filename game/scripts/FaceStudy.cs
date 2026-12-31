using Godot;

namespace Lumera.Game;

/// <summary>
/// ESSAI (issue 19) : le visage de Lumera en vrai modèle 3D, construit par le code. Pas utilisé par le jeu :
/// seulement par la capture --visage=1 (--visage=2 : sans les cheveux, pour juger les formes ; --angle=degrés).
///
/// Principe : la forme est d'abord décrite par une « distance à la surface » (négative dedans, positive dehors),
/// en mêlant des volumes simples ; on en tire ensuite un maillage lisse. Les mesures sont en centimètres
/// d'une tête adulte : les yeux sont à y = 0, le sommet du crâne à 11, le menton à -11, z va vers l'avant.
/// La lumière est calculée une fois et rangée dans la couleur de chaque sommet.
/// </summary>
public static class FaceStudy
{
    /// <summary>Fabrique l'image dans une vue à part (son propre monde 3D), et l'affiche par-dessus le jeu.</summary>
    public static SubViewport Open(Node parent, int mode, float angle)
    {
        var view = new SubViewport
        {
            Size = new Vector2I(960, 1200), OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        var layer = new CanvasLayer { Layer = 120 };
        parent.AddChild(layer);
        layer.AddChild(view);
        layer.AddChild(new TextureRect
        {
            Texture = view.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            AnchorRight = 1, AnchorBottom = 1,
        });
        view.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.025f, 0.035f, 0.085f),
            },
        });
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        var head = new Shape();
        view.AddChild(new MeshInstance3D { Mesh = head.Skin(mode != 2), MaterialOverride = material });
        view.AddChild(new MeshInstance3D { Mesh = head.Lashes(), MaterialOverride = material });
        if (mode != 2) view.AddChild(new MeshInstance3D { Mesh = head.Hair(), MaterialOverride = material });
        // Objectif long (peu de déformation), tournant autour de la tête ; un angle positif va vers la lumière.
        var turn = Mathf.DegToRad(angle);
        var target = new Vector3(0, -1.8f, 0.5f);
        var camera = new Camera3D { Fov = 17, Near = 1, Far = 600, Current = true };
        view.AddChild(camera);
        camera.Position = target + new Vector3(-Mathf.Sin(turn), 0, Mathf.Cos(turn)) * 118;
        camera.LookAt(target);
        return view;
    }

    /// <summary>La tête : ses volumes, sa peau, ses cils et sa chevelure.</summary>
    private sealed class Shape
    {
        private static readonly Vector3 Key = new Vector3(-0.50f, 0.48f, 0.72f).Normalized();

        // ---------- Le profil du crâne et de la face, hauteur par hauteur (sans nez ni lèvres) ----------
        // y, avant, arrière, demi-largeur, centre de la coupe, rondeur de la face
        private static readonly float[][] Sections =
        [
            [-11.25f, 6.4f, 5.6f, 0.2f, 6.0f, 2.0f],
            [-10.9f, 7.9f, 3.8f, 1.55f, 5.4f, 2.1f],
            [-10.0f, 8.30f, 1.6f, 2.75f, 4.4f, 2.15f],
            [-9.0f, 8.15f, -0.2f, 3.65f, 3.2f, 2.1f],
            [-7.8f, 8.25f, -1.6f, 4.55f, 2.2f, 2.05f],
            [-6.3f, 8.45f, -3.0f, 5.25f, 1.5f, 2.05f],
            [-4.6f, 8.55f, -4.6f, 5.85f, 1.0f, 2.1f],
            [-2.6f, 8.45f, -6.4f, 6.40f, 0.6f, 2.2f],
            [-0.8f, 8.30f, -8.0f, 6.55f, 0.2f, 2.3f],
            [0.6f, 8.45f, -8.8f, 6.65f, 0.0f, 2.35f],
            [2.0f, 9.05f, -9.4f, 6.85f, -0.2f, 2.4f],
            [4.0f, 9.05f, -9.8f, 7.05f, -0.4f, 2.35f],
            [6.0f, 8.55f, -9.7f, 6.95f, -0.6f, 2.25f],
            [8.0f, 7.45f, -8.9f, 6.25f, -0.7f, 2.15f],
            [9.6f, 5.6f, -7.3f, 4.9f, -0.8f, 2.1f],
            [10.6f, 3.3f, -5.2f, 3.1f, -0.9f, 2.0f],
            [11.15f, 0.2f, -2.2f, 0.5f, -1.0f, 2.0f],
        ];
        private const float Low = -11.25f, High = 11.15f, Step = 0.02f;
        private readonly float[][] _table;

        // Les traits : des courbes (points et rayons) posées sur le visage, un seul côté (le visage est symétrique).
        private readonly (Vector3 A, Vector3 B, float Ra, float Rb)[] _upperLip, _lowerLip, _mouth, _lidEdge, _lidLine, _crease, _underLid, _philtrum;

        public Shape()
        {
            var count = (int)((High - Low) / Step) + 2;
            _table = new float[count][];
            for (var i = 0; i < count; i++) _table[i] = Spline(Math.Min(High, Low + i * Step));

            _upperLip = Chain([new(0, -6.12f, 8.55f), new(0.45f, -6.00f, 8.60f), new(0.95f, -6.12f, 8.42f), new(1.7f, -6.38f, 7.95f), new(2.35f, -6.55f, 7.35f)],
                [0.40f, 0.40f, 0.34f, 0.21f, 0.04f]);
            _lowerLip = Chain([new(0, -7.20f, 8.36f), new(0.8f, -7.20f, 8.30f), new(1.6f, -7.02f, 7.88f), new(2.3f, -6.60f, 7.32f)],
                [0.50f, 0.48f, 0.32f, 0.04f]);
            _mouth = Chain([new(0, -6.66f, 9.12f), new(0.7f, -6.60f, 9.05f), new(1.55f, -6.66f, 8.50f), new(2.22f, -6.56f, 7.82f)],
                [0.16f, 0.14f, 0.10f, 0.03f]);
            _philtrum = Chain([new(0, -4.75f, 9.22f), new(0, -5.55f, 9.34f)], [0.14f, 0.17f]);

            // La fente des yeux clos : une courbe douce qui descend au milieu, posée devant le globe.
            _lidLine = Lid(-0.02f, 0.10f, [0.07f, 0.10f, 0.11f, 0.10f, 0.05f]);
            _lidEdge = Lid(0.17f, -0.02f, [0.05f, 0.17f, 0.20f, 0.17f, 0.05f]);
            _underLid = Lid(-0.27f, -0.08f, [0.04f, 0.13f, 0.15f, 0.13f, 0.04f]);
            _crease = Chain([new(1.75f, 0.42f, 7.95f), new(2.6f, 0.78f, 8.18f), new(3.5f, 0.82f, 8.05f), new(4.4f, 0.55f, 7.50f), new(4.9f, 0.28f, 6.95f)],
                [0.05f, 0.14f, 0.16f, 0.13f, 0.03f]);
        }

        /// <summary>Hauteur de la fente de l'œil, u allant du coin intérieur (0) au coin extérieur (1).</summary>
        private static float LidY(float u) => -0.12f - 0.46f * MathF.Sin(MathF.PI * MathF.Pow(u, 0.92f)) + 0.14f * u;
        private static float LidX(float u) => 1.65f + 3.05f * u;
        private static float LidZ(float u) => 7.22f + 0.78f * MathF.Sin(MathF.PI * u * 0.93f + 0.14f) - 0.42f * u;

        private static (Vector3, Vector3, float, float)[] Lid(float dy, float dz, float[] radii)
        {
            var points = new Vector3[9];
            var r = new float[9];
            for (var i = 0; i < 9; i++)
            {
                var u = i / 8f;
                points[i] = new Vector3(LidX(u), LidY(u) + dy * MathF.Sin(MathF.PI * (0.08f + 0.84f * u)), LidZ(u) + dz);
                var k = u * (radii.Length - 1);
                var j = Math.Min(radii.Length - 2, (int)k);
                r[i] = Mathf.Lerp(radii[j], radii[j + 1], k - j);
            }
            return Chain(points, r);
        }

        /// <summary>Une courbe lisse (points et rayons), découpée en petits morceaux pour qu'on ne voie aucune cassure.</summary>
        private static (Vector3, Vector3, float, float)[] Chain(Vector3[] points, float[] radii)
        {
            const int cuts = 5;
            var fine = new List<(Vector3 At, float R)>();
            for (var i = 0; i < points.Length - 1; i++)
                for (var s = 0; s < cuts; s++)
                {
                    var t = s / (float)cuts;
                    var before = i == 0 ? points[0] * 2 - points[1] : points[i - 1];
                    if (i == 0 && Math.Abs(points[0].X) < 0.01f) before = new Vector3(-points[1].X, points[1].Y, points[1].Z);
                    var after = points[Math.Min(points.Length - 1, i + 2)];
                    fine.Add((points[i].CubicInterpolate(points[i + 1], before, after, t), Mathf.Lerp(radii[i], radii[i + 1], t)));
                }
            fine.Add((points[^1], radii[^1]));
            return Enumerable.Range(0, fine.Count - 1).Select(i => (fine[i].At, fine[i + 1].At, fine[i].R, fine[i + 1].R)).ToArray();
        }

        private static float[] Spline(float y)
        {
            var i = 0;
            while (i < Sections.Length - 2 && y > Sections[i + 1][0]) i++;
            float[] a = Sections[Math.Max(0, i - 1)], b = Sections[i], c = Sections[i + 1], d = Sections[Math.Min(Sections.Length - 1, i + 2)];
            var h = c[0] - b[0];
            var t = Math.Clamp((y - b[0]) / h, 0, 1);
            var result = new float[5];
            for (var k = 1; k < 6; k++)
            {
                var m1 = (c[k] - a[k]) / Math.Max(0.01f, c[0] - a[0]) * h;
                var m2 = (d[k] - b[k]) / Math.Max(0.01f, d[0] - b[0]) * h;
                float t2 = t * t, t3 = t2 * t;
                result[k - 1] = (2 * t3 - 3 * t2 + 1) * b[k] + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * c[k] + (t3 - t2) * m2;
            }
            return result;
        }

        // ---------- Volumes simples et manières de les mêler ----------
        private static float Union(float a, float b, float k)
        {
            var h = Math.Clamp(0.5f + 0.5f * (b - a) / k, 0, 1);
            return b + (a - b) * h - k * h * (1 - h);
        }
        private static float Carve(float a, float b, float k) => -Union(-a, b, k);

        private static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
        {
            var q = p - c;
            var k0 = (q / r).Length();
            var k1 = (q / (r * r)).Length();
            return k1 < 1e-6f ? -Math.Min(r.X, Math.Min(r.Y, r.Z)) : k0 * (k0 - 1) / k1;
        }

        private static float Tube(Vector3 p, (Vector3 A, Vector3 B, float Ra, float Rb)[] chain)
        {
            // Le point de la courbe le plus proche, puis son épaisseur à cet endroit (pas de stries).
            float best = 1e9f, radius = 0;
            foreach (var (a, b, ra, rb) in chain)
            {
                var ab = b - a;
                var t = Math.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0, 1);
                var d = (p - a - ab * t).Length();
                if (d >= best) continue;
                best = d;
                radius = ra + (rb - ra) * t;
            }
            return best - radius;
        }

        /// <summary>Le crâne et la face sans les traits.</summary>
        private float Skull(Vector3 p)
        {
            var y = Math.Clamp(p.Y, Low, High);
            var k = (y - Low) / Step;
            var i = (int)k;
            float[] a = _table[i], b = _table[i + 1];
            var f = k - i;
            float front = a[0] + (b[0] - a[0]) * f, back = a[1] + (b[1] - a[1]) * f, width = Math.Max(0.15f, a[2] + (b[2] - a[2]) * f);
            float centre = a[3] + (b[3] - a[3]) * f, round = a[4] + (b[4] - a[4]) * f;
            var forward = p.Z >= centre;
            var depth = Math.Max(0.15f, forward ? front - centre : centre - back);
            var n = forward ? round : 2.1f;
            float u = Math.Abs(p.X) / width, v = Math.Abs(p.Z - centre) / depth;
            var r = MathF.Pow(MathF.Pow(u, n) + MathF.Pow(v, n), 1 / n);
            var d = (r - 1) * Math.Min(width, depth);
            var outside = Math.Max(p.Y - High, Low - p.Y);
            return outside > 0 ? MathF.Sqrt(MathF.Max(d, 0) * MathF.Max(d, 0) + outside * outside) : d;
        }

        /// <summary>La distance à la peau, traits compris.</summary>
        private float Distance(Vector3 at)
        {
            // Symétrie arrondie au milieu, pour ne pas y laisser de pli.
            var p = new Vector3(MathF.Sqrt(at.X * at.X + 0.05f), at.Y, at.Z);
            var d = Skull(p);

            // Le cou, qui s'évase vers les épaules.
            var t = Math.Clamp((-p.Y - 6) / 13, 0, 1);
            var axis = new Vector2(p.X, p.Z - (-0.6f - 1.2f * t));
            var radius = 4.3f - 0.3f * MathF.Sin(MathF.PI * t) + 5.5f * MathF.Pow(Math.Clamp((-p.Y - 12) / 8, 0, 1), 2);
            var neck = Math.Max(axis.Length() - radius, Math.Max(p.Y + 4.5f, -p.Y - 19.5f));
            d = Union(d, neck, 1.3f);
            d = Union(d, Tube(p, [(new(3.7f, -6.0f, -2.2f), new(2.6f, -11.0f, 0.5f), 0.5f, 0.62f), (new(2.6f, -11.0f, 0.5f), new(0.9f, -16.5f, 2.4f), 0.62f, 0.35f)]), 1.3f);

            if (p.Z < 3 || p.Y < -13 || p.Y > 6) return d;

            // Pommettes et arcades.
            d = Union(d, Ellipsoid(p, new(3.8f, -2.0f, 5.9f), new(1.6f, 1.1f, 1.5f)), 1.4f);
            d = Union(d, Ellipsoid(p, new(2.9f, 1.55f, 7.5f), new(2.4f, 0.7f, 1.05f)), 1.7f);
            // Orbite, puis le globe recouvert par la paupière.
            d = Carve(d, Ellipsoid(p, new(3.0f, 0.05f, 9.3f), new(1.85f, 1.3f, 1.9f)), 1.15f);
            d = Union(d, Ellipsoid(p, new(3.15f, -0.18f, 6.35f), new(1.65f, 1.18f, 1.58f)), 0.75f);
            d = Union(d, Tube(p, _lidEdge), 0.28f);
            d = Union(d, Tube(p, _underLid), 0.30f);
            d = Carve(d, Tube(p, _lidLine), 0.10f);
            d = Carve(d, Tube(p, _crease), 0.30f);

            // Nez : arête fine, pointe ronde, ailes.
            var nose = Tube(p, [(new(0, 0.55f, 7.9f), new(0, -1.4f, 8.9f), 0.54f, 0.62f), (new(0, -1.4f, 8.9f), new(0, -3.05f, 9.95f), 0.62f, 0.64f)]);
            nose = Union(nose, Ellipsoid(p, new(0, -3.3f, 9.88f), new(0.70f, 0.70f, 0.74f)), 0.55f);
            nose = Union(nose, Ellipsoid(p, new(0.88f, -3.72f, 8.92f), new(0.62f, 0.54f, 0.82f)), 0.62f);
            nose = Union(nose, Tube(p, [(new(0, -3.75f, 9.9f), new(0, -4.2f, 8.75f), 0.34f, 0.31f)]), 0.5f);
            d = Union(d, nose, 0.95f);
            d = Carve(d, Ellipsoid(p, new(0.58f, -4.28f, 9.36f), new(0.29f, 0.19f, 0.55f)), 0.28f);

            // Bouche : deux lèvres, la fente, la gouttière sous le nez, le creux au-dessus du menton.
            d = Carve(d, Tube(p, _philtrum), 0.35f);
            var lips = Union(Tube(p, _upperLip), Tube(p, _lowerLip), 0.12f);
            d = Union(d, lips, 0.42f);
            d = Carve(d, Tube(p, _mouth), 0.16f);
            d = Carve(d, Ellipsoid(p, new(0, -8.45f, 9.05f), new(1.7f, 0.42f, 0.85f)), 0.75f);
            d = Union(d, Ellipsoid(p, new(0, -9.85f, 7.45f), new(1.55f, 0.95f, 1.2f)), 1.0f);
            return d;
        }

        private Vector3 Normal(Vector3 p, float e = 0.05f) => new Vector3(
            Distance(p + new Vector3(e, 0, 0)) - Distance(p - new Vector3(e, 0, 0)),
            Distance(p + new Vector3(0, e, 0)) - Distance(p - new Vector3(0, e, 0)),
            Distance(p + new Vector3(0, 0, e)) - Distance(p - new Vector3(0, 0, e))).Normalized();

        /// <summary>La profondeur de la peau vue de face, au point (x, y).</summary>
        private float FrontZ(float x, float y)
        {
            var z = 14f;
            for (var i = 0; i < 200; i++)
            {
                var d = Distance(new Vector3(x, y, z));
                if (d < 0.01f) break;
                z -= Math.Max(0.01f, d * 0.6f);
            }
            return z;
        }

        // ---------- Couleur et lumière ----------
        private static float Smooth(float a, float b, float x)
        {
            var t = Math.Clamp((x - a) / (b - a), 0, 1);
            return t * t * (3 - 2 * t);
        }

        private static float Curve(Vector2 p, params Vector2[] c)
        {
            // Distance à une courbe lisse passant par les points donnés.
            var best = 1e9f;
            var previous = c[0];
            for (var i = 0; i < c.Length - 1; i++)
                for (var s = 1; s <= 8; s++)
                {
                    var next = c[i].CubicInterpolate(c[i + 1], c[Math.Max(0, i - 1)], c[Math.Min(c.Length - 1, i + 2)], s / 8f);
                    var ab = next - previous;
                    var t = Math.Clamp((p - previous).Dot(ab) / Math.Max(1e-6f, ab.LengthSquared()), 0, 1);
                    best = Math.Min(best, (p - previous - ab * t).Length());
                    previous = next;
                }
            return best;
        }

        // Un trait net au cœur, avec un halo très léger autour.
        private static float Line(float d, float width) => 0.85f * (1 - Smooth(width * 0.15f, width * 1.45f, d)) + 0.15f * MathF.Exp(-d * d / (width * width * 14));

        /// <summary>Les fins motifs de lumière (vus de face, les deux côtés pareils). Renvoie (turquoise, violet).</summary>
        private static (float, float) Motifs(Vector3 p)
        {
            if (p.Z < 1) return (0, 0);
            var q = new Vector2(Math.Abs(p.X), p.Y);
            float teal = 0, violet = 0;
            // Au front : une goutte, et deux rameaux qui montent vers les tempes.
            var drop = new Vector2(q.X / 0.24f, (q.Y - 3.55f) / 0.66f).Length();
            teal += Line(Math.Abs(drop - 1) * 0.26f, 0.075f);
            teal += Line((q - new Vector2(0, 3.55f)).Length(), 0.13f);
            teal += Line(Curve(q, new(0.05f, 4.55f), new(0.5f, 5.3f), new(1.5f, 5.75f), new(2.9f, 5.55f), new(4.1f, 4.75f), new(5.2f, 4.45f), new(6.2f, 4.9f)), 0.075f);
            violet += Line(Curve(q, new(1.5f, 5.75f), new(2.2f, 6.35f), new(3.3f, 6.55f), new(4.3f, 6.3f)), 0.065f);
            violet += Line(Curve(q, new(0, 4.6f), new(0, 5.6f), new(0, 6.8f)), 0.06f);
            // Sur la pommette : deux filets qui partent de la tempe.
            teal += Line(Curve(q, new(6.3f, 0.7f), new(5.6f, -0.9f), new(4.8f, -1.75f), new(3.7f, -2.05f), new(2.75f, -1.8f)), 0.07f);
            violet += Line(Curve(q, new(6.1f, -0.9f), new(5.35f, -2.35f), new(4.35f, -2.95f), new(3.6f, -2.95f)), 0.065f);
            foreach (var (x, y, r) in new[] { (2.35f, -1.68f, 0.10f), (3.25f, -2.95f, 0.085f), (6.0f, 3.2f, 0.11f), (5.75f, 2.75f, 0.07f) })
                violet += Line((q - new Vector2(x, y)).Length(), r);
            // Au menton et le long du cou.
            teal += Line(Curve(q, new(0, -8.95f), new(0, -9.6f), new(0, -10.3f)), 0.06f);
            violet += Line(Curve(q, new(4.1f, -8.6f), new(3.5f, -10.9f), new(2.0f, -12.8f), new(0.7f, -14.4f), new(0, -15.8f)), 0.08f);
            teal += Line((q - new Vector2(0, -16.5f)).Length(), 0.22f);
            return (Math.Min(1, teal), Math.Min(1, violet));
        }

        private static Color Mix(Color a, Color b, float t) => a.Lerp(b, Math.Clamp(t, 0, 1));

        /// <summary>La couleur finale d'un point de la peau : teinte, ombres douces, reflets colorés, motifs.</summary>
        private Color Shade(Vector3 p, Vector3 n, bool motifs, bool hair)
        {
            var ax = Math.Abs(p.X);
            var colour = new Color(0.80f, 0.69f, 0.72f);
            float Blob(float x, float y, float rx, float ry) =>
                MathF.Exp(-((ax - x) * (ax - x) / (rx * rx) + (p.Y - y) * (p.Y - y) / (ry * ry)));
            var front = Smooth(3, 5, p.Z);
            colour = Mix(colour, new Color(0.83f, 0.56f, 0.62f), 0.45f * Blob(4.0f, -2.6f, 1.6f, 1.2f) * front);
            colour = Mix(colour, new Color(0.80f, 0.55f, 0.62f), 0.35f * Blob(0, -3.4f, 0.9f, 0.8f) * front);
            colour = Mix(colour, new Color(0.55f, 0.40f, 0.66f), 0.42f * Blob(3.0f, 0.15f, 1.5f, 0.65f) * front);
            // Lèvres.
            var lips = Math.Min(Tube(new(ax, p.Y, p.Z), _upperLip), Tube(new(ax, p.Y, p.Z), _lowerLip));
            colour = Mix(colour, new Color(0.62f, 0.32f, 0.47f), 0.92f * (1 - Smooth(-0.02f, 0.16f, lips)) * (p.Z > 6 ? 1 : 0));
            colour = Mix(colour, new Color(0.28f, 0.13f, 0.25f), 0.68f * (1 - Smooth(0.0f, 0.12f, Tube(new(ax, p.Y, p.Z), _mouth))));
            // Fente des yeux et pli de la paupière.
            colour = Mix(colour, new Color(0.24f, 0.14f, 0.30f), 0.75f * (1 - Smooth(0.0f, 0.12f, Tube(new(ax, p.Y, p.Z), _lidLine))));
            colour = Mix(colour, new Color(0.45f, 0.30f, 0.52f), 0.35f * (1 - Smooth(0.0f, 0.25f, Tube(new(ax, p.Y, p.Z), _crease))));
            // Sourcils : une ombre fine et arquée (les poils sont ajoutés avec les cils).
            if (p.Z > 4)
            {
                var brow = Curve(new(ax, p.Y), BrowCurve);
                var thick = Mathf.Lerp(0.36f, 0.10f, Smooth(2.5f, 5.8f, ax));
                colour = Mix(colour, new Color(0.34f, 0.25f, 0.40f), 0.48f * (1 - Smooth(0, thick * 1.5f, brow)) * Smooth(0.9f, 1.9f, ax));
            }
            // Le cuir chevelu.
            var scalp = hair ? Math.Max(Smooth(-0.3f, 0.5f, p.Y - (8.25f - MathF.Pow(ax / 6.2f, 2.4f) * 4.6f)),
                Math.Max(Smooth(-1.0f, 1.0f, -0.6f - p.Z) * Smooth(-7, -4, p.Y), Smooth(6.1f, 6.8f, ax) * Smooth(2, 4, p.Y))) : 0;
            colour = Mix(colour, new Color(0.13f, 0.10f, 0.26f), scalp);

            // Creux plus sombres.
            var occlusion = 0f;
            foreach (var (h, w) in new[] { (0.18f, 0.9f), (0.45f, 0.55f), (1.0f, 0.3f), (2.2f, 0.12f) })
                occlusion += Math.Max(0, h - Distance(p + n * h)) * w;
            var ao = Math.Clamp(1 - occlusion * 0.55f, 0.35f, 1);
            // Ombre portée douce vers la lumière principale.
            var shadow = 1f;
            for (var t = 0.35f; t < 9;)
            {
                var h = Distance(p + n * 0.06f + Key * t);
                shadow = Math.Min(shadow, Math.Clamp(3.2f * h / t + 0.25f, 0, 1));
                if (shadow <= 0.02f) break;
                t += Math.Clamp(h, 0.2f, 1.2f);
            }
            var wrap = Math.Clamp((n.Dot(Key) + 0.35f) / 1.35f, 0, 1);
            var lit = new Color(0.25f, 0.25f, 0.42f).Lerp(new Color(0.40f, 0.33f, 0.45f), Math.Clamp(0.5f - 0.5f * n.Y, 0, 1)) * ao
                      + new Color(1.0f, 0.92f, 0.90f) * (MathF.Pow(wrap, 1.35f) * (0.35f + 0.65f * shadow) * 0.82f);
            var result = colour * lit;
            var gloss = MathF.Pow(Math.Max(0, n.Dot((Key + Vector3.Back).Normalized())), 26) * shadow * (lips < 0.1f ? 0.22f : 0.07f);
            result += new Color(gloss, gloss, gloss * 1.1f);
            // Lisérés : turquoise d'un côté, violet de l'autre.
            var right = MathF.Pow(Math.Max(0, n.Dot(new Vector3(0.85f, 0, -0.53f))), 3) * ao;
            var left = MathF.Pow(Math.Max(0, n.Dot(new Vector3(-0.75f, 0, -0.66f))), 3) * ao;
            result += new Color(0.10f, 0.62f, 0.66f) * (right * 0.85f) + new Color(0.48f, 0.22f, 0.75f) * (left * 0.45f);

            if (motifs && scalp < 0.5f)
            {
                var (teal, violet) = Motifs(p);
                result = Mix(result, new Color(0.38f, 0.93f, 0.90f), teal * 0.85f);
                result = Mix(result, new Color(0.66f, 0.45f, 0.98f), violet * 0.80f);
            }
            // Le bas du cou se fond dans la nuit.
            result = Mix(result, new Color(0.025f, 0.035f, 0.085f), Smooth(12.5f, 19f, -p.Y));
            result.A = 1;
            return result;
        }

        // ---------- Le maillage de la peau (« surface nets » : un sommet par case traversée par la surface) ----------
        public ArrayMesh Skin(bool finished)
        {
            const float cell = 0.085f;
            var origin = new Vector3(-10.5f, -19.6f, -11f);
            int nx = 248, ny = 368, nz = 272;
            var field = new float[nx * ny * nz];
            const int block = 8;
            var reach = cell * block * 1.8f;
            Parallel.For(0, (nz + block - 1) / block, bz =>
            {
                for (var by = 0; by < ny; by += block)
                    for (var bx = 0; bx < nx; bx += block)
                    {
                        var z0 = bz * block;
                        var middle = Distance(origin + new Vector3(bx + block / 2f, by + block / 2f, z0 + block / 2f) * cell);
                        var near = Math.Abs(middle) < reach;
                        for (var z = z0; z < Math.Min(nz, z0 + block); z++)
                            for (var y = by; y < Math.Min(ny, by + block); y++)
                                for (var x = bx; x < Math.Min(nx, bx + block); x++)
                                    field[(z * ny + y) * nx + x] = near ? Distance(origin + new Vector3(x, y, z) * cell) : middle;
                    }
            });

            var index = new Dictionary<int, int>(600_000);
            var cells = new List<Vector3>(600_000);
            int[] offsets = [0, 1, nx, nx + 1, nx * ny, nx * ny + 1, nx * ny + nx, nx * ny + nx + 1];
            (int, int)[] edges = [(0, 1), (2, 3), (4, 5), (6, 7), (0, 2), (1, 3), (4, 6), (5, 7), (0, 4), (1, 5), (2, 6), (3, 7)];
            var v = new float[8];
            for (var z = 0; z < nz - 1; z++)
                for (var y = 0; y < ny - 1; y++)
                    for (var x = 0; x < nx - 1; x++)
                    {
                        var at = (z * ny + y) * nx + x;
                        var inside = 0;
                        for (var c = 0; c < 8; c++)
                        {
                            v[c] = field[at + offsets[c]];
                            if (v[c] < 0) inside++;
                        }
                        if (inside is 0 or 8) continue;
                        var sum = Vector3.Zero;
                        var found = 0;
                        foreach (var (a, b) in edges)
                        {
                            if (v[a] < 0 == v[b] < 0) continue;
                            var t = v[a] / (v[a] - v[b]);
                            var pa = new Vector3(a & 1, (a >> 1) & 1, a >> 2);
                            var pb = new Vector3(b & 1, (b >> 1) & 1, b >> 2);
                            sum += pa.Lerp(pb, t);
                            found++;
                        }
                        index[at] = cells.Count;
                        cells.Add(origin + (new Vector3(x, y, z) + sum / found) * cell);
                    }

            var indices = new List<int>(3_600_000);
            int[] strides = [1, nx, nx * ny];
            for (var z = 1; z < nz - 1; z++)
                for (var y = 1; y < ny - 1; y++)
                    for (var x = 1; x < nx - 1; x++)
                    {
                        var at = (z * ny + y) * nx + x;
                        for (var axis = 0; axis < 3; axis++)
                        {
                            if (field[at] < 0 == field[at + strides[axis]] < 0) continue;
                            int u = strides[(axis + 1) % 3], w = strides[(axis + 2) % 3];
                            if (!index.TryGetValue(at - u - w, out var a) || !index.TryGetValue(at - w, out var b)
                                || !index.TryGetValue(at, out var c) || !index.TryGetValue(at - u, out var d)) continue;
                            indices.AddRange([a, b, c, a, c, d]);
                        }
                    }

            var positions = cells.ToArray();
            var colours = new Color[positions.Length];
            Parallel.For(0, positions.Length, i =>
            {
                var p = positions[i];
                var n = Normal(p);
                p -= n * Math.Clamp(Distance(p), -cell, cell);
                positions[i] = p;
                colours[i] = Shade(p, Normal(p), finished, finished);
            });
            return Build(positions, colours, indices.ToArray());
        }

        private static ArrayMesh Build(Vector3[] positions, Color[] colours, int[] indices)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = positions;
            arrays[(int)Mesh.ArrayType.Color] = colours;
            arrays[(int)Mesh.ArrayType.Index] = indices;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }

        /// <summary>Des mèches en volume : des tubes effilés le long d'une ligne.</summary>
        private sealed class Strands
        {
            private readonly List<Vector3> _positions = [];
            private readonly List<Color> _colours = [];
            private readonly List<int> _indices = [];

            public void Add(Vector3[] path, float radius, Func<float, Vector3, Color> colour, float tip = 0.08f, float root = 0.6f, int sides = 5)
            {
                var start = _positions.Count;
                for (var i = 0; i < path.Length; i++)
                {
                    var t = i / (path.Length - 1f);
                    var along = (path[Math.Min(path.Length - 1, i + 1)] - path[Math.Max(0, i - 1)]).Normalized();
                    var side = along.Cross(Math.Abs(along.Z) > 0.9f ? Vector3.Up : Vector3.Back).Normalized();
                    var other = along.Cross(side);
                    var r = radius * Mathf.Lerp(root, 1, Smooth(0, 0.15f, t)) * Mathf.Lerp(1, tip, Smooth(0.55f, 1, t));
                    for (var s = 0; s < sides; s++)
                    {
                        var a = MathF.Tau * s / sides;
                        var n = side * MathF.Cos(a) + other * MathF.Sin(a);
                        _positions.Add(path[i] + n * r);
                        _colours.Add(colour(t, n));
                    }
                    if (i == 0) continue;
                    for (var s = 0; s < sides; s++)
                    {
                        int a = start + (i - 1) * sides + s, b = start + (i - 1) * sides + (s + 1) % sides;
                        _indices.AddRange([a, b, b + sides, a, b + sides, a + sides]);
                    }
                }
            }

            public ArrayMesh Mesh() => Build(_positions.ToArray(), _colours.ToArray(), _indices.ToArray());
        }

        private static readonly Vector2[] BrowCurve = [new(1.35f, 1.55f), new(2.5f, 1.98f), new(3.7f, 2.22f), new(4.55f, 2.10f), new(5.15f, 1.80f)];

        /// <summary>Les cils des paupières closes et les poils des sourcils.</summary>
        public ArrayMesh Lashes()
        {
            var strands = new Strands();
            var random = new Random(19);
            float R() => (float)random.NextDouble();
            foreach (var side in new[] { -1f, 1f })
            {
                Vector3 Mirror(Vector3 q) => new(q.X * side, q.Y, q.Z);
                // La ligne des cils, continue.
                var line = Enumerable.Range(0, 25).Select(i =>
                {
                    var u = i / 24f;
                    float x = LidX(u), y = LidY(u) + 0.04f;
                    return Mirror(new Vector3(x, y, FrontZ(x, y) + 0.06f));
                }).ToArray();
                strands.Add(line, 0.075f, (_, _) => new Color(0.17f, 0.09f, 0.25f), 0.35f, 0.3f);
                for (var i = 0; i < 110; i++)
                {
                    var u = 0.04f + 0.96f * (i + R() * 0.8f) / 110f;
                    float x = LidX(u), y = LidY(u) + 0.02f;
                    var from = new Vector3(x, y, FrontZ(x, y) + 0.02f);
                    var length = (0.25f + 0.55f * Smooth(0, 0.75f, u)) * (0.75f + 0.35f * R());
                    var outward = -0.15f + 0.85f * u + (R() - 0.5f) * 0.15f;
                    var path = Enumerable.Range(0, 7).Select(j =>
                    {
                        var t = j / 6f;
                        return Mirror(from + new Vector3(outward * t, -0.85f * t + 0.22f * t * t, 0.55f * t + 0.1f * t * t) * length);
                    }).ToArray();
                    strands.Add(path, 0.028f, (t, _) => new Color(0.16f, 0.08f, 0.24f).Lerp(new Color(0.30f, 0.18f, 0.45f), t), 0.1f, 1);
                }
                for (var i = 0; i < 170; i++)
                {
                    var u = (i + R()) / 170f * (BrowCurve.Length - 1);
                    var k = Math.Min(BrowCurve.Length - 2, (int)u);
                    var on = BrowCurve[k].CubicInterpolate(BrowCurve[k + 1], BrowCurve[Math.Max(0, k - 1)], BrowCurve[Math.Min(BrowCurve.Length - 1, k + 2)], u - k);
                    var spread = Mathf.Lerp(0.26f, 0.07f, Smooth(2.5f, 5.8f, on.X));
                    on.Y += (R() - 0.5f) * 2 * spread;
                    // Les poils montent au début du sourcil puis se couchent vers la tempe.
                    var lie = Smooth(1.4f, 3.2f, on.X);
                    var direction = new Vector2(Mathf.Lerp(0.25f, 1, lie), Mathf.Lerp(0.9f, -0.05f - (on.X > 4.4f ? 0.35f : 0), lie)).Normalized();
                    var path = Enumerable.Range(0, 4).Select(j =>
                    {
                        var at = on + direction * (0.55f * j / 3f);
                        return Mirror(new Vector3(at.X, at.Y, FrontZ(at.X, at.Y) + 0.03f));
                    }).ToArray();
                    strands.Add(path, 0.022f, (_, _) => new Color(0.30f, 0.21f, 0.37f), 0.1f, 1);
                }
            }
            return strands.Mesh();
        }

        /// <summary>La chevelure : une raie au milieu, des mèches qui contournent le visage et tombent en ondulant.</summary>
        public ArrayMesh Hair()
        {
            var locks = new List<(Vector3[] Guide, float Spread, float Phase, float Hue, float Layer, int Count, float Side)>();
            var random = new Random(7);
            float R() => (float)random.NextDouble();
            // Chaque mèche : de la raie (devant → derrière) jusqu'aux pointes, en passant par les tempes et les épaules.
            Vector3[] front = [new(0.08f, 9.2f, 6.8f), new(2.7f, 8.4f, 7.4f), new(5.7f, 5.6f, 6.0f), new(7.1f, 0.6f, 3.0f), new(6.8f, -6.0f, 0.8f), new(7.8f, -12.5f, 1.8f), new(9.4f, -21f, 2.4f)];
            Vector3[] side = [new(0.08f, 11.1f, 1.0f), new(4.2f, 10.0f, 0.4f), new(7.4f, 5.5f, -0.8f), new(7.9f, -0.5f, -2.6f), new(7.2f, -7.0f, -3.4f), new(8.8f, -13.5f, -2.2f), new(10.0f, -22f, -1.4f)];
            Vector3[] back = [new(0.08f, 10.8f, -4.5f), new(3.4f, 9.3f, -7.8f), new(5.6f, 4.6f, -10.0f), new(6.6f, -2.0f, -9.6f), new(6.0f, -8.5f, -7.4f), new(6.8f, -14.5f, -6.8f), new(7.4f, -22f, -6.0f)];
            Vector3[] rear = [new(0.08f, 8.0f, -9.0f), new(0.8f, 4.5f, -11.0f), new(1.4f, 0.5f, -11.0f), new(1.8f, -4.0f, -9.4f), new(2.0f, -9.0f, -7.8f), new(2.2f, -15f, -7.6f), new(2.4f, -22f, -6.8f)];
            Vector3[][] sets = [front, side, back, rear];
            foreach (var s in new[] { -1f, 1f })
                for (var i = 0; i < 54; i++)
                {
                    var k = (i + R() * 0.7f) / 54f * 3;
                    var j = Math.Min(2, (int)k);
                    var guide = new Vector3[7];
                    for (var c = 0; c < 7; c++)
                    {
                        var q = sets[j][c].Lerp(sets[j + 1][c], k - j);
                        if (c >= 2) q += new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f) * (c * 0.3f);
                        guide[c] = new Vector3(q.X * s, q.Y, q.Z);
                    }
                    var length = 0.35f + 0.65f * R();
                    guide[6] = guide[5].Lerp(guide[6], length);
                    locks.Add((guide, 0.55f + 0.45f * R(), R() * MathF.Tau, R(), R() * 1.1f, 36, s));
                }
            // Quelques mèches fines et libres près du visage.
            foreach (var s in new[] { -1f, 1f })
                locks.Add(([new(0.1f * s, 9.2f, 6.9f), new(2.8f * s, 8.4f, 7.9f), new(5.9f * s, 4.6f, 6.8f), new(7.3f * s, -0.8f, 3.8f), new(6.8f * s, -6.5f, 2.4f), new(7.4f * s, -11.5f, 3.4f), new(6.8f * s, -16f, 4.0f)],
                    0.28f, 1 + s, 0.8f, 0.5f, 12, s));

            var strands = new Strands();
            foreach (var (guide, spread, phase, hue, layer, count, s) in locks)
                for (var n = 0; n < count; n++)
                {
                    var offset = new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f) * 2 * spread;
                    var tone = R();
                    var cut = 0.90f + 0.10f * R();
                    const int steps = 56;
                    var path = new Vector3[steps];
                    for (var i = 0; i < steps; i++)
                    {
                        var u = i / (steps - 1f) * 6 * cut;
                        var k = Math.Min(5, (int)u);
                        var q = guide[k].CubicInterpolate(guide[k + 1], guide[Math.Max(0, k - 1)], guide[Math.Min(6, k + 2)], u - k);
                        var t = u / 6;
                        var wave = Smooth(0.3f, 0.75f, t);
                        q += new Vector3(MathF.Sin(t * 16 + phase) * 0.75f * s, 0, MathF.Sin(t * 16 + phase + 1.3f) * 0.95f) * wave;
                        // Serrées à la raie, les mèches s'ouvrent puis se resserrent vers les pointes.
                        q += offset * (0.15f + Smooth(0, 0.35f, t) * (1 - 0.72f * Smooth(0.45f, 1, t)));
                        var d = Skull(q);
                        var keep = 0.12f + (layer + 0.55f * Smooth(6, 10, q.Y)) * Smooth(0, 0.16f, t) + 0.1f * tone;
                        if (d < keep && q.Y > -10)
                        {
                            const float e = 0.05f;
                            var away = new Vector3(Skull(q + new Vector3(e, 0, 0)) - d, Skull(q + new Vector3(0, e, 0)) - d, Skull(q + new Vector3(0, 0, e)) - d).Normalized();
                            q += away * (keep - d);
                        }
                        path[i] = q;
                    }
                    strands.Add(path, 0.095f + 0.06f * R(), (t, normal) =>
                    {
                        var colour = new Color(0.06f, 0.06f, 0.17f).Lerp(new Color(0.23f, 0.13f, 0.40f), hue);
                        colour = colour.Lerp(new Color(0.11f, 0.33f, 0.44f), Smooth(0.45f, 1, t) * 0.85f);
                        var light = 0.55f + 0.75f * MathF.Max(0, normal.Dot(Key));
                        // Un bandeau de reflet sur le haut de la chevelure.
                        var sheen = MathF.Exp(-MathF.Pow((t - 0.19f) / 0.085f, 2)) * MathF.Max(0, normal.Dot(Key)) * (0.25f + 0.5f * tone);
                        colour = colour * (light * (0.8f + 0.4f * tone)) + new Color(0.35f, 0.38f, 0.75f) * sheen;
                        if (n == 0 && hue > 0.55f) colour = colour.Lerp(new Color(0.36f, 0.85f, 0.88f), 0.55f * Smooth(0.2f, 0.6f, t));
                        colour = colour.Lerp(new Color(0.025f, 0.035f, 0.085f), Smooth(0.82f, 1, t) * 0.7f);
                        colour.A = 1;
                        return colour;
                    });
                }
            return strands.Mesh();
        }
    }
}
