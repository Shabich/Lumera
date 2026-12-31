namespace Lumera.Core;

/// <summary>Image RGBA de 32×32 pixels.</summary>
public sealed class Image32
{
    public const int Size = 32;
    public readonly byte[] Rgba = new byte[Size * Size * 4];

    public void Set(int x, int y, int rgb, int alpha = 255)
    {
        var i = ((y & 31) * Size + (x & 31)) * 4;
        Rgba[i] = (byte)(rgb >> 16);
        Rgba[i + 1] = (byte)(rgb >> 8);
        Rgba[i + 2] = (byte)rgb;
        Rgba[i + 3] = (byte)alpha;
    }
}

/// <summary>Textures originales, dessinées par le code. La couche « lueur » est ce qui brille la nuit.</summary>
public static partial class Textures
{
    /// <summary>Couleur moyenne des pixels opaques (0xRRVVBB).</summary>
    public static int Average(Image32 image)
    {
        long r = 0, g = 0, b = 0, n = 0;
        for (var i = 0; i < image.Rgba.Length; i += 4)
        {
            if (image.Rgba[i + 3] < 128) continue;
            r += image.Rgba[i];
            g += image.Rgba[i + 1];
            b += image.Rgba[i + 2];
            n++;
        }
        return n == 0 ? 0 : (int)((r / n << 16) | (g / n << 8) | (b / n));
    }

    /// <summary>
    /// Version moins détaillée : par paquets de 2×2 (16) ou couleur unie (1).
    /// La découpe (transparence) reste celle d'origine, sinon les plantes deviendraient des carrés.
    /// </summary>
    public static Image32 Simplify(Image32 source, int size)
    {
        if (size >= Image32.Size) return source;
        var result = new Image32();
        var flat = Average(source);
        for (var y = 0; y < Image32.Size; y++)
        for (var x = 0; x < Image32.Size; x++)
        {
            var alpha = source.Rgba[(y * Image32.Size + x) * 4 + 3];
            var color = flat;
            if (size > 1)
            {
                // Premier pixel opaque du paquet.
                var step = Image32.Size / size;
                for (var k = 0; k < step * step; k++)
                {
                    var i = ((y / step * step + k / step) * Image32.Size + x / step * step + k % step) * 4;
                    if (source.Rgba[i + 3] < 128) continue;
                    color = (source.Rgba[i] << 16) | (source.Rgba[i + 1] << 8) | source.Rgba[i + 2];
                    break;
                }
            }
            result.Set(x, y, color, alpha);
        }
        return result;
    }

    /// <summary>Toutes les couches de texture : celles du jeu, puis celles du catalogue.</summary>
    public static IEnumerable<Tile> All => Enumerable.Range(0, Kit.FirstTile + Kit.TileCount).Select(i => (Tile)i);

    public static string NameOf(Tile tile) => (int)tile < Kit.FirstTile ? tile.ToString() : Kit.TileName(tile);

    public static (Image32 Color, Image32 Glow) Draw(Tile tile)
    {
        var color = new Image32();
        var glow = new Image32();
        for (var y = 0; y < 32; y++)
        for (var x = 0; x < 32; x++) glow.Set(x, y, 0);

        if ((int)tile >= Kit.FirstTile)
        {
            Kit.Paint(tile, color, glow);
            return (color, glow);
        }
        // La lanterne éteinte : la même, verre sombre et sans lueur.
        if (tile == Tile.LanterneEteinte)
        {
            var lit = Draw(Tile.Lanterne).Color;
            for (var i = 0; i < lit.Rgba.Length; i++) color.Rgba[i] = i % 4 == 3 ? lit.Rgba[i] : (byte)(lit.Rgba[i] * 0.42);
            return (color, glow);
        }
        if (!DrawDwarf(tile, color, glow) && !DrawAbyss(tile, color, glow) && !DrawEssential(tile, color, glow) && !DrawEcho(tile, color, glow) && !DrawFlora(tile, color, glow) && !DrawArms(tile, color, glow) && !DrawIcon(tile, color, glow) && !DrawRich(tile, color, glow)) DrawBlock(tile, color, glow);
        return (color, glow);
    }

    private static void Sparks(Image32 color, Image32 glow, Tile tile, int count, int rgb)
    {
        for (var i = 0; i < count; i++)
        {
            var r = Noise.Hash(200 + (int)tile, i, 0, 0);
            int x = (int)(r % 32), y = (int)((r >> 8) % 32);
            color.Set(x, y, rgb);
            glow.Set(x, y, rgb);
        }
    }

}
