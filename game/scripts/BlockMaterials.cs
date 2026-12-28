using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Envoie les textures à la carte graphique et règle les deux shaders.</summary>
public sealed class BlockMaterials
{
    public readonly ShaderMaterial Solid = new() { Shader = GD.Load<Shader>("res://shaders/blocs.gdshader") };
    public readonly ShaderMaterial Water = new() { Shader = GD.Load<Shader>("res://shaders/eau.gdshader") };
    public readonly ImageTexture[] Icons;

    public BlockMaterials()
    {
        var colors = new Godot.Collections.Array<Image>();
        var glows = new Godot.Collections.Array<Image>();
        var tiles = System.Enum.GetValues<Tile>();
        Icons = new ImageTexture[tiles.Length];
        foreach (var tile in tiles)
        {
            var (color, glow) = Textures.Draw(tile);
            var image = ToImage(color);
            Icons[(int)tile] = ImageTexture.CreateFromImage(image);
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
        Solid.SetShaderParameter("couche_plante", (float)Tile.HerbeLueur);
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
