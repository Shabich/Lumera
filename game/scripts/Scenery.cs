using Godot;

namespace Lumera.Game;

/// <summary>
/// Le paysage vivant de l'accueil, entièrement dessiné par le code : ciel, planète aux anneaux, nuages,
/// montagnes, îles volantes et lucioles. Chaque couche n'est dessinée qu'une fois (et quand la fenêtre
/// change de taille) ; ensuite on la déplace seulement, ce qui ne coûte presque rien.
/// </summary>
public sealed partial class Scenery : Control
{
    /// <summary>Une couche : un dessin fait une fois, puis déplacé.</summary>
    private sealed partial class Layer : Control
    {
        public required Action<Layer, Vector2> Painter { get; init; }
        public Vector2 Area;

        public override void _Draw() => Painter(this, Area);
    }

    private readonly List<(Layer Layer, Action<Layer, double> Move)> _moving = [];
    private readonly List<Layer> _layers = [];
    private double _time;

    public Scenery()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Add(Sky);
        Add(Planet, (l, t) => l.Position = new Vector2(0, (float)Math.Sin(t * 0.11) * 4));
        // Des étoiles qui scintillent : trois groupes dont seule la transparence change.
        for (var group = 0; group < 3; group++)
        {
            var g = group;
            Add((l, s) => Stars(l, s, g), (l, t) => l.Modulate = new Color(1, 1, 1, 0.65f + 0.35f * (float)Math.Sin(t * (0.7 + g * 0.45) + g * 2)));
        }
        Add((l, s) => Clouds(l, s, 5, 0.2f, 0.75f, new Color(0.7f, 0.66f, 0.95f, 0.3f)), Drift(7));
        Add((l, s) => Ridge(l, s, 0.60f, 0.12f, new Color("5a5590"), 11, false), Sway(6, 0.05));
        Add((l, s) => Island(l, s, 0.14f, 0.34f, 0.85f, 3), Bob(9, 0.55, 0));
        Add((l, s) => Island(l, s, 0.86f, 0.50f, 1.15f, 5), Bob(12, 0.43, 2));
        Add((l, s) => Island(l, s, 0.70f, 0.20f, 0.45f, 8), Bob(6, 0.7, 4));
        Add((l, s) => Clouds(l, s, 4, 0.52f, 1.1f, new Color(0.9f, 0.76f, 0.9f, 0.3f)), Drift(15));
        Add((l, s) => Ridge(l, s, 0.74f, 0.10f, new Color("333866"), 23, true), Sway(11, 0.05));
        Add((l, s) => Ridge(l, s, 0.87f, 0.07f, new Color("17203c"), 41, true), Sway(17, 0.05));
        for (var i = 0; i < 24; i++) Firefly(i);
        Resized += Repaint;
        Repaint();
    }

    private Layer Add(Action<Layer, Vector2> painter, Action<Layer, double>? move = null)
    {
        var layer = new Layer { Painter = painter, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(layer);
        _layers.Add(layer);
        if (move is not null) _moving.Add((layer, move));
        return layer;
    }

    private void Repaint()
    {
        foreach (var layer in _layers)
        {
            layer.Area = Size;
            layer.QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _time += delta;
        foreach (var (layer, move) in _moving) move(layer, _time);
    }

    private static Action<Layer, double> Bob(float height, double speed, double phase) =>
        (l, t) => l.Position = new Vector2(0, (float)Math.Sin(t * speed + phase) * height);

    private static Action<Layer, double> Sway(float width, double speed) =>
        (l, t) => l.Position = new Vector2((float)Math.Sin(t * speed * 2) * width, 0);

    /// <summary>Les nuages défilent sans fin : ils sont dessinés deux fois, côte à côte.</summary>
    private static Action<Layer, double> Drift(double pixelsPerSecond) =>
        (l, t) => l.Position = new Vector2(l.Area.X > 0 ? -(float)(t * pixelsPerSecond % l.Area.X) : 0, 0);

    private static void Sky(Layer l, Vector2 s)
    {
        Color[] colors = [new("0d0f2b"), new("2b2a63"), new("6d5592"), new("d98f86"), new("f4c98f")];
        float[] at = [0, 0.3f, 0.55f, 0.74f, 1];
        for (var i = 0; i + 1 < colors.Length; i++)
            l.DrawPolygon([new(0, at[i] * s.Y), new(s.X, at[i] * s.Y), new(s.X, at[i + 1] * s.Y), new(0, at[i + 1] * s.Y)],
                [colors[i], colors[i], colors[i + 1], colors[i + 1]]);
    }

    private static void Stars(Layer l, Vector2 s, int group)
    {
        var random = new Random(100 + group);
        for (var i = 0; i < 55; i++)
        {
            var at = new Vector2(random.NextSingle() * s.X, random.NextSingle() * random.NextSingle() * s.Y * 0.7f);
            var size = random.Next(8) == 0 ? 3 : 2;
            l.DrawRect(new Rect2(at, new Vector2(size, size)), new Color(1, 0.96f, 0.85f, 0.4f + random.NextSingle() * 0.6f));
        }
    }

    private static void Planet(Layer l, Vector2 s)
    {
        var radius = s.Y * 0.17f;
        var centre = new Vector2(s.X * 0.82f, s.Y * 0.14f);
        void Rings(float from, float to)
        {
            for (var ring = 0; ring < 6; ring++)
            {
                var points = new Vector2[41];
                for (var i = 0; i < points.Length; i++)
                {
                    var a = from + (to - from) * i / 40;
                    var r = radius * (1.35f + ring * 0.13f);
                    points[i] = centre + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.22f).Rotated(-0.16f);
                }
                l.DrawPolyline(points, new Color(0.86f, 0.84f, 1, ring % 2 == 0 ? 0.34f : 0.18f), radius * 0.045f, true);
            }
        }
        // Les anneaux passent derrière, puis devant la planète.
        Rings(Mathf.Pi, Mathf.Tau);
        l.DrawCircle(centre, radius, new Color("8c8fd0"), true, -1, true);
        l.DrawCircle(centre + new Vector2(-radius * 0.12f, -radius * 0.14f), radius * 0.82f, new Color("a9b3e6"), true, -1, true);
        l.DrawCircle(centre + new Vector2(-radius * 0.28f, -radius * 0.32f), radius * 0.45f, new Color("c6d3f5"), true, -1, true);
        Rings(0, Mathf.Pi);
    }

    private static void Clouds(Layer l, Vector2 s, int count, float height, float scale, Color color)
    {
        var random = new Random((int)(height * 1000));
        for (var i = 0; i < count; i++)
        {
            var at = new Vector2((i + random.NextSingle() * 0.6f) * s.X / count, s.Y * (height + (random.NextSingle() - 0.5f) * 0.18f));
            var width = s.Y * (0.12f + random.NextSingle() * 0.14f) * scale;
            // Un nuage : des bandes aux bords ronds, empilées.
            for (var band = 0; band < 3; band++)
            {
                var w = width * (1 - band * 0.28f);
                var h = width * 0.11f;
                var start = at + new Vector2((width - w) * random.NextSingle(), -band * h * 0.8f);
                foreach (var copy in (float[])[0, s.X])
                {
                    var p = start + new Vector2(copy, 0);
                    l.DrawRect(new Rect2(p.X, p.Y - h / 2, w, h), color);
                    l.DrawCircle(p, h / 2, color);
                    l.DrawCircle(p + new Vector2(w, 0), h / 2, color);
                }
            }
        }
    }

    /// <summary>Une chaîne de collines en marches, comme un monde de cubes vu de loin.</summary>
    private static void Ridge(Layer l, Vector2 s, float level, float amplitude, Color color, int seed, bool trees)
    {
        var random = new Random(seed);
        var step = Math.Max(10, s.Y / 42);
        var (a, b) = (random.NextSingle() * 6, random.NextSingle() * 6);
        // Plus large que l'écran : la couche se balance sans montrer ses bords.
        for (var x = -40f; x < s.X + 40; x += step)
        {
            var u = x / s.Y;
            var relief = Mathf.Sin(u * 3.1f + a) * 0.55f + Mathf.Sin(u * 7.3f + b) * 0.3f + (random.NextSingle() - 0.5f) * 0.18f;
            var y = Mathf.Round((s.Y * (level - relief * amplitude)) / (step * 0.5f)) * step * 0.5f;
            l.DrawRect(new Rect2(x, y, step + 1, s.Y - y + 2), color);
            l.DrawRect(new Rect2(x, y, step + 1, step * 0.22f), color.Lightened(0.14f));
            if (trees && random.Next(5) == 0) Tree(l, new Vector2(x + step / 2, y), step * (0.55f + random.NextSingle() * 0.4f), color.Darkened(0.12f));
        }
    }

    private static void Tree(Layer l, Vector2 foot, float unit, Color color)
    {
        l.DrawRect(new Rect2(foot.X - unit * 0.15f, foot.Y - unit, unit * 0.3f, unit), color);
        for (var i = 0; i < 3; i++)
        {
            var width = unit * (1.7f - i * 0.45f);
            l.DrawRect(new Rect2(foot.X - width / 2, foot.Y - unit * (1.55f + i * 0.6f), width, unit * 0.65f), color);
        }
    }

    private static void Island(Layer l, Vector2 s, float x, float y, float scale, int seed)
    {
        var random = new Random(seed);
        var cube = s.Y * 0.022f * scale;
        var centre = new Vector2(s.X * x, s.Y * y);
        const int half = 6;
        for (var i = -half; i <= half; i++)
        {
            var left = centre.X + i * cube - cube / 2;
            var depth = 1 + (int)((1 - Math.Abs(i) / (half + 1f)) * 5) + random.Next(2);
            for (var j = 0; j < depth; j++)
                l.DrawRect(new Rect2(left, centre.Y + j * cube, cube + 0.5f, cube + 0.5f),
                    j == 0 ? new Color("58b98a") : j < 3 ? new Color("8a5f62").Darkened(j * 0.08f) : new Color("5b5284").Darkened(random.NextSingle() * 0.15f));
            l.DrawRect(new Rect2(left, centre.Y, cube + 0.5f, cube * 0.3f), new Color("8fdcaa"));
        }
        for (var i = 0; i < 3; i++)
        {
            var at = new Vector2(centre.X + (i - 1) * cube * 3.6f, centre.Y);
            var leaves = i == 1 ? new Color("e58ab4") : new Color("2f8f80");
            Tree(l, at, cube * (i == 1 ? 1.9f : 1.3f), leaves);
        }
        // Un filet d'eau tombe de l'île et se perd dans le vide.
        var fall = centre.X + cube * 2.2f;
        l.DrawPolygon([new(fall, centre.Y), new(fall + cube * 0.6f, centre.Y), new(fall + cube * 0.6f, centre.Y + cube * 13), new(fall, centre.Y + cube * 13)],
            [new Color(0.7f, 0.92f, 1, 0.85f), new Color(0.7f, 0.92f, 1, 0.85f), new Color(0.7f, 0.92f, 1, 0), new Color(0.7f, 0.92f, 1, 0)]);
    }

    private void Firefly(int index)
    {
        var random = new Random(500 + index);
        var (x, y) = (random.NextSingle(), 0.6f + random.NextSingle() * 0.38f);
        var (speed, phase) = (0.25 + random.NextDouble() * 0.45, random.NextDouble() * 6);
        var color = index % 3 == 0 ? new Color("7ff5e4") : new Color("ffe08a");
        Add((l, _) =>
        {
            l.DrawCircle(Vector2.Zero, 7, new Color(color, 0.12f));
            l.DrawCircle(Vector2.Zero, 2.2f, color);
        }, (l, t) =>
        {
            l.Position = new Vector2(x * l.Area.X + (float)Math.Sin(t * speed + phase) * 40,
                y * l.Area.Y + (float)Math.Cos(t * speed * 1.4 + phase) * 22);
            l.Modulate = new Color(1, 1, 1, 0.45f + 0.55f * (float)Math.Abs(Math.Sin(t * speed * 2 + phase)));
        });
    }
}
