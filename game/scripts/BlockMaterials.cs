using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Envoie les textures à la carte graphique et règle les deux shaders.</summary>
public sealed class BlockMaterials
{
    public readonly ShaderMaterial Solid = new() { Shader = GD.Load<Shader>("res://shaders/blocs.gdshader") };
    public readonly ShaderMaterial Water = new() { Shader = GD.Load<Shader>("res://shaders/eau_reflets.gdshader") };
    private readonly ImageTexture[] _icons;
    /// <summary>Faux en qualité basse : les effets coûteux sont coupés.</summary>
    public bool Fine = true;
    private readonly System.Collections.Generic.Dictionary<int, ImageTexture> _shapes = [];
    /// <summary>Les icônes en volume des pièces portées, toutes préparées au chargement.</summary>
    private readonly System.Collections.Generic.Dictionary<int, ImageTexture> _pieces = [];

    /// <summary>
    /// Le lissage qui convient à une icône : les grandes images des pièces sont réduites en douceur,
    /// les dessins en pixels restent nets.
    /// </summary>
    public static CanvasItem.TextureFilterEnum FilterFor(Texture2D? icon) =>
        icon is not null && icon.GetWidth() > Image32.Size ? CanvasItem.TextureFilterEnum.LinearWithMipmaps : CanvasItem.TextureFilterEnum.Nearest;

    private void DrawPieces()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        System.Threading.Tasks.Parallel.ForEach(ItemIcons.Items, item => ItemIcons.Rgba(item));
        foreach (var item in ItemIcons.Items)
        {
            var image = Image.CreateFromData(ItemIcons.Side, ItemIcons.Side, false, Image.Format.Rgba8, ItemIcons.Rgba(item));
            image.FixAlphaEdges();
            image.GenerateMipmaps();
            _pieces[item] = ImageTexture.CreateFromImage(image);
        }
        GD.Print($"Icônes en volume : {_pieces.Count} en {watch.Elapsed.TotalMilliseconds:F0} ms");
    }

    /// <summary>L'image d'un objet dans le sac ; les blocs du catalogue sont vus en volume.</summary>
    public ImageTexture IconOf(int item)
    {
        if (_pieces.TryGetValue(item, out var piece)) return piece;
        // Tout bloc qui a un volume est montré en volume ; les plantes et les objets restent à plat.
        if (Items.AsBlock(item) is not { } block || block == Block.Torche || Blocks.Get(block).Shape is Shape.Cross or Shape.None or Shape.Liquid)
            return _icons[(int)Items.Get(item).Icon];
        if (!_shapes.TryGetValue(item, out var icon))
            _shapes[item] = icon = ImageTexture.CreateFromImage(ToImage(Kit.Icon(block)));
        return icon;
    }

    public BlockMaterials(int textureSize = Image32.Size)
    {
        var tiles = System.Linq.Enumerable.ToArray(Textures.All);
        _icons = new ImageTexture[tiles.Length];
        // Les icônes du sac gardent tous leurs détails.
        foreach (var tile in tiles) _icons[(int)tile] = ImageTexture.CreateFromImage(ToImage(Textures.Draw(tile).Color));
        Solid.SetShaderParameter("couche_plante", (float)Tile.HerbeLueur);
        // Les huit premières plantes de décor ondulent aussi.
        Solid.SetShaderParameter("couche_flore", (float)Tile.Fougere);
        Solid.SetShaderParameter("couche_algue", (float)Tile.Algue);
        var plants = new int[32];
        foreach (var block in System.Enum.GetValues<Block>())
            if (Blocks.Get(block) is { Shape: Shape.Cross } info)
                plants[(int)info.Side >> 5] |= 1 << ((int)info.Side & 31);
        Solid.SetShaderParameter("plantes", plants);
        DrawPieces();
        Load(textureSize);
    }

    private static readonly Shader Flat = GD.Load<Shader>("res://shaders/blocs.gdshader");

    /// <summary>Choisit la version du shader : avec ou sans ombres portées (les réglages restent).</summary>
    public void UseShadows(bool shadows) =>
        Solid.Shader = shadows ? GD.Load<Shader>("res://shaders/blocs_ombres.gdshader") : Flat;

    /// <summary>En qualité basse, l'eau ne lit ni l'image ni les profondeurs (les réglages restent).</summary>
    public void UseReflections(bool reflections) =>
        Water.Shader = GD.Load<Shader>(reflections ? "res://shaders/eau_reflets.gdshader" : "res://shaders/eau.gdshader");

    /// <summary>Recharge les textures du monde : 32, 16 ou 1 (couleurs unies).</summary>
    public void Load(int textureSize)
    {
        var colors = new Godot.Collections.Array<Image>();
        var glows = new Godot.Collections.Array<Image>();
        foreach (var tile in Textures.All)
        {
            var (color, glow) = Textures.Draw(tile);
            var image = ToImage(Textures.Simplify(color, textureSize));
            image.GenerateMipmaps();
            colors.Add(image);
            var light = ToImage(glow);
            light.GenerateMipmaps();
            glows.Add(light);
        }
        var albedo = new Texture2DArray();
        albedo.CreateFromImages(colors);
        var emission = new Texture2DArray();
        emission.CreateFromImages(glows);
        Solid.SetShaderParameter("albedo", albedo);
        Solid.SetShaderParameter("lueur", emission);
        Water.SetShaderParameter("albedo", albedo);
    }

    private static Image ToImage(Image32 source) =>
        Image.CreateFromData(Image32.Size, Image32.Size, false, Image.Format.Rgba8, source.Rgba);

    public void Set(string name, Variant value)
    {
        Solid.SetShaderParameter(name, value);
        Water.SetShaderParameter(name, value);
    }
}
