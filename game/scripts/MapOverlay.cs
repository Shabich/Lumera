using Godot;

namespace Lumera.Game;

/// <summary>Un lieu de la carte : un ami, un village, un sanctuaire… <see cref="Id"/> le reconnaît d'une fois sur l'autre.</summary>
public sealed record MapMark(string Id, string Name, double X, double Z, Color Color);

/// <summary>Les repères dessinés par-dessus une carte : des losanges, leurs noms, et la flèche de la boussole.</summary>
public sealed partial class MapOverlay : Control
{
    public readonly record struct Pin(Vector2 At, Color Color, bool Tracked, string? Name);

    public List<Pin> Pins { get; } = [];
    /// <summary>La flèche au bord : sa place et sa direction (depuis le centre), ou null.</summary>
    public (Vector2 At, Vector2 Way, Color Color)? Arrow { get; set; }

    private static readonly Color Ink = new("12091a");

    public MapOverlay()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Draw()
    {
        foreach (var pin in Pins)
        {
            var big = pin.Tracked ? 9f : 6f;
            Diamond(pin.At, big + 2, Ink);
            if (pin.Tracked) Diamond(pin.At, big, Colors.White);
            Diamond(pin.At, pin.Tracked ? big - 3 : big, pin.Color);
            if (pin.Name is not { } name) continue;
            var font = PixelUi.Font;
            var wide = font.GetStringSize(name, fontSize: 16).X;
            // Le nom ne sort pas de la carte.
            var at = new Vector2(Mathf.Clamp(pin.At.X - wide / 2, 2, Mathf.Max(2, Size.X - wide - 2)),
                pin.At.Y < 34 ? pin.At.Y + 26 : pin.At.Y - 13);
            DrawStringOutline(font, at, name, fontSize: 16, size: 6, modulate: Ink);
            DrawString(font, at, name, fontSize: 16, modulate: Theming.Cream);
        }
        if (Arrow is not { } arrow) return;
        var side = new Vector2(-arrow.Way.Y, arrow.Way.X);
        Vector2[] Shape(float grow) =>
        [
            arrow.At + arrow.Way * (10 + grow), arrow.At - arrow.Way * (6 + grow) + side * (8 + grow),
            arrow.At - arrow.Way * (6 + grow) - side * (8 + grow),
        ];
        DrawColoredPolygon(Shape(2.5f), Ink);
        DrawColoredPolygon(Shape(0), arrow.Color);
    }

    private void Diamond(Vector2 at, float half, Color color) =>
        DrawColoredPolygon([at + new Vector2(0, -half), at + new Vector2(half, 0), at + new Vector2(0, half), at + new Vector2(-half, 0)], color);
}
