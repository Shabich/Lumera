using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le style en pixels de l'interface : la police, les reliefs gris, les petites icônes. Tout est dessiné ici.</summary>
public static class PixelUi
{
    private static FontFile? _font;

    /// <summary>La police de Lumera ; celle du moteur sert de secours pour un signe qu'elle ne connaît pas.</summary>
    public static Font Font => _font ??= MakeFont();

    private static FontFile MakeFont()
    {
        var font = new FontFile
        {
            Data = PixelFont.Build(),
            Antialiasing = TextServer.FontAntialiasing.Gray,
            Hinting = TextServer.Hinting.None,
            SubpixelPositioning = TextServer.SubpixelPositioning.Disabled,
        };
        font.Fallbacks = [ThemeDB.FallbackFont];
        return font;
    }

    public static readonly Color Ink = new("3a3a3a");
    private static readonly Color Black = new("0c0c0e");

    /// <summary>Un cadre étirable : liseré sombre, lumière en haut à gauche et ombre en bas à droite (ou l'inverse).</summary>
    public static StyleBoxTexture Bevel(Color fill, Color light, Color dark, bool outline, int margin)
    {
        const int side = 12;
        var image = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        image.Fill(fill);
        var edge = outline ? 2 : 0;
        if (outline)
        {
            image.FillRect(new Rect2I(0, 0, side, side), Black);
            image.FillRect(new Rect2I(2, 2, side - 4, side - 4), fill);
        }
        image.FillRect(new Rect2I(edge, edge, side - edge * 2, 2), light);
        image.FillRect(new Rect2I(edge, edge, 2, side - edge * 2), light);
        image.FillRect(new Rect2I(edge + 2, side - edge - 2, side - edge * 2 - 2, 2), dark);
        image.FillRect(new Rect2I(side - edge - 2, edge + 2, 2, side - edge * 2 - 2), dark);
        var box = new StyleBoxTexture { Texture = ImageTexture.CreateFromImage(image) };
        box.SetTextureMarginAll(edge + 2);
        box.SetContentMarginAll(margin);
        return box;
    }

    /// <summary>La grande fenêtre gris clair du sac et du coffre.</summary>
    public static StyleBoxTexture GreyPanel() =>
        Bevel(new Color("c6c6c6"), new Color("ffffff"), new Color("555555"), true, 16);

    /// <summary>Une case en creux.</summary>
    public static StyleBoxTexture GreySlot(Color fill) =>
        Bevel(fill, new Color("373737"), new Color("ffffff"), false, 6);

    /// <summary>Un bouton plat, avec une ombre portée en bas à droite.</summary>
    public static StyleBoxFlat Button(Color fill, Color top, int shadow = 4)
    {
        var box = new StyleBoxFlat
        {
            BgColor = fill, BorderColor = top, AntiAliasing = false,
            ShadowColor = new Color(0, 0, 0, 0.55f), ShadowSize = 1, ShadowOffset = new Vector2(shadow, shadow),
        };
        box.BorderWidthTop = 2;
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (14, 14, 8, 8);
        return box;
    }

    public static readonly Color Dark = new("2c2d31"), DarkTop = new("3d3f45"), Green = new("3c8a50"), GreenTop = new("62c47a");

    /// <summary>Met un bouton en vert : c'est l'action principale de l'écran.</summary>
    public static void MakeGreen(Godot.Button button)
    {
        button.AddThemeStyleboxOverride("normal", Button(Green, GreenTop));
        button.AddThemeStyleboxOverride("hover", Button(new Color("47a35f"), new Color("8be6a0")));
        button.AddThemeStyleboxOverride("pressed", Button(new Color("2f6d3f"), GreenTop, 2));
    }

    /// <summary>Une petite image dessinée point par point : « . » vide, une lettre par couleur.</summary>
    public static ImageTexture Icon(string[] rows, int scale = 2)
    {
        var width = rows[0].Length;
        var image = Image.CreateEmpty(width * scale, rows.Length * scale, false, Image.Format.Rgba8);
        for (var y = 0; y < rows.Length; y++)
        for (var x = 0; x < width; x++)
        {
            Color? color = rows[y][x] switch
            {
                '#' => new Color("eeeeee"), 'v' => new Color("62c47a"), 't' => new Color("38e8d0"),
                'o' => new Color("f2c46d"), 'g' => new Color("7a7c84"), _ => null,
            };
            if (color is { } c) image.FillRect(new Rect2I(x * scale, y * scale, scale, scale), c);
        }
        return ImageTexture.CreateFromImage(image);
    }

    public static readonly string[] Paw =
        ["..##..##..", "..##..##..", "##......##", "##..##..##", "...####...", "..######..", ".########.", ".###..###."];
    public static readonly string[] Keyboard =
        ["############", "#..........#", "#.##.##.##.#", "#..........#", "#.##.##.##.#", "#..........#", "#..######..#", "############"];
    public static readonly string[] Link =
        ["..tttt....", ".t....t...", "t......t..", "t...oo.t..", ".t.o..to..", "..ott...o.", "..o.....o.", "...o....o.", "....oooo.."];
}

/// <summary>Le nom du jeu, en grandes lettres de pierre taillée, avec de l'épaisseur.</summary>
public sealed partial class Logo : Control
{
    private const string Word = "LUMERA";
    private readonly int _unit;

    public Logo(int unit)
    {
        _unit = unit;
        var columns = Word.Sum(c => PixelFont.Glyphs[c].Width + 1) - 1;
        CustomMinimumSize = new Vector2(columns * unit + unit, 7 * unit + unit * 2);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var pixels = new List<(int X, int Y)>();
        var left = 0;
        foreach (var c in Word)
        {
            var glyph = PixelFont.Glyphs[c];
            for (var y = 0; y < glyph.Rows.Length; y++)
            for (var x = 0; x < glyph.Width; x++)
                if (glyph.Lit(x, y))
                    pixels.Add((left + x, y));
            left += glyph.Width + 1;
        }
        var u = (float)_unit;
        var rim = u * 0.3f;
        var depth = u * 0.75f;
        Rect2 At((int X, int Y) p, float grow, float down) =>
            new(p.X * u - grow + rim, p.Y * u - grow + rim + down, u + grow * 2, u + grow * 2);
        // Le contour noir, puis l'épaisseur, puis la face.
        foreach (var p in pixels) { DrawRect(At(p, rim, 0), new Color("14141a")); DrawRect(At(p, rim, depth), new Color("14141a")); }
        foreach (var p in pixels) DrawRect(At(p, 0, depth), new Color("4a4f63"));
        var lit = pixels.ToHashSet();
        var random = new Random(7);
        foreach (var p in pixels)
        {
            var face = new Color("dfe4ea").Lerp(new Color("9aa6bb"), p.Y / 6f);
            DrawRect(At(p, 0, 0), face);
            // Le grain de la pierre.
            var half = u / 2;
            for (var i = 0; i < 4; i++)
                DrawRect(new Rect2(At(p, 0, 0).Position + new Vector2(i % 2 * half, i / 2 * half), new Vector2(half, half)),
                    new Color(random.Next(2) == 0 ? 0 : 1, random.Next(2) == 0 ? 0.9f : 1, 1, (float)random.NextDouble() * 0.13f));
            // Un liseré turquoise sur les arêtes du dessus : la lumière de Lumera.
            if (!lit.Contains((p.X, p.Y - 1)))
                DrawRect(new Rect2(At(p, 0, 0).Position, new Vector2(u, u * 0.22f)), new Color("8ff7e6"));
        }
    }
}
