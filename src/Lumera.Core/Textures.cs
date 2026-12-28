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
public static class Textures
{
    public static (Image32 Color, Image32 Glow) Draw(Tile tile)
    {
        var color = new Image32();
        var glow = new Image32();
        for (var y = 0; y < 32; y++)
        for (var x = 0; x < 32; x++) glow.Set(x, y, 0);

        switch (tile)
        {
            case Tile.HerbeDessus:
                Grain(color, tile, 0x3F8F4E, 0x57A95A, 0x6FBF63, 0x2F7A4A);
                Sparks(color, glow, tile, 9, 0x38E8D0);
                break;
            case Tile.HerbeCote:
                Grain(color, tile, 0x6B4A39, 0x7A5542, 0x5C3F33, 0x8A634A);
                for (var x = 0; x < 32; x++)
                for (var y = 0; y < 5 + (int)(Noise.Hash(1, x / 2, 0, 0) % 5); y++)
                    color.Set(x, y, Noise.Hash(2, x, y, 0) % 3 == 0 ? 0x6FBF63 : 0x4C9C54);
                break;
            case Tile.Terre:
                Grain(color, tile, 0x6B4A39, 0x7A5542, 0x5C3F33, 0x8A634A);
                break;
            case Tile.Pierre:
                Grain(color, tile, 0x7E8089, 0x898C95, 0x72747E, 0x93969E);
                Cracks(color, tile, 0x5F616B, 6);
                break;
            case Tile.Ardoise:
                Grain(color, tile, 0x3B3D52, 0x44475E, 0x333448, 0x4C4F69);
                for (var y = 7; y < 32; y += 9)
                for (var x = 0; x < 32; x++) color.Set(x, y + (int)(Noise.Hash(3, x / 5, y, 0) % 2), 0x282939);
                break;
            case Tile.Sable:
                Grain(color, tile, 0xE3CF9C, 0xEBDAAC, 0xD8C28C, 0xF2E4BC);
                break;
            case Tile.Eau:
                Grain(color, tile, 0x1F6FA8, 0x2378B0, 0x1B66A0, 0x2A86BA, alpha: 170);
                for (var i = 0; i < 6; i++)
                {
                    var r = Noise.Hash(4, i, 0, 0);
                    for (var k = 0; k < 7; k++) color.Set((int)(r % 32) + k, (int)((r >> 8) % 32), 0x6FC7E0, 190);
                }
                break;
            case Tile.TroncCote:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var stripe = Noise.Hash(5, x / 2, 0, 0) % 3;
                    var knot = Noise.Hash(6, x, y / 3, 0) % 11 == 0;
                    color.Set(x, y, knot ? 0x6E5747 : stripe == 0 ? 0xA08569 : stripe == 1 ? 0x91785E : 0xAE9275);
                }
                break;
            case Tile.TroncBout:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var ring = Math.Max(Math.Abs(x * 2 - 31), Math.Abs(y * 2 - 31)) / 2;
                    color.Set(x, y, ring >= 13 ? 0x91785E : ring % 4 < 2 ? 0xD3B78F : 0xBB9D76);
                }
                break;
            case Tile.Feuillage:
                Grain(color, tile, 0x2C7A5E, 0x38916A, 0x21644F, 0x47A873);
                Sparks(color, glow, tile, 7, 0x9B6CFF);
                break;
            case Tile.Planches:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var plank = y / 8;
                    var joint = y % 8 == 7 || x == (plank * 13 + 5) % 32;
                    color.Set(x, y, joint ? 0x7C5D43 : Noise.Hash(7, x / 6, y, 0) % 3 == 0 ? 0xB89068 : 0xC79F74);
                }
                break;
            case Tile.HerbeLueur:
                for (var blade = 0; blade < 7; blade++)
                {
                    var r = Noise.Hash(8, blade, 0, 0);
                    int x = 4 + blade * 4, height = 10 + (int)(r % 16), lean = (int)((r >> 8) % 7) - 3;
                    for (var i = 0; i < height; i++)
                    {
                        var px = x + lean * i * i / (height * height);
                        var tip = i >= height - 3;
                        color.Set(px, 31 - i, tip ? 0x8FFFF0 : 0x3E9E7A);
                        color.Set(px + 1, 31 - i, tip ? 0x38E8D0 : 0x2F7F68);
                        if (!tip) continue;
                        glow.Set(px, 31 - i, 0x38E8D0);
                        glow.Set(px + 1, 31 - i, 0x38E8D0);
                    }
                }
                break;
            case Tile.CoeurDuMonde:
                Grain(color, tile, 0x171325, 0x1F1A33, 0x100D1C, 0x282142);
                Sparks(color, glow, tile, 12, 0x4AA8FF);
                break;
            case Tile.PierrePlume:
                Grain(color, tile, 0xC9C6DE, 0xD6D3EA, 0xBBB8D2, 0xE4E2F4);
                Cracks(color, tile, 0x9D99BC, 4);
                break;
            case Tile.Lanterne:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var frame = x < 4 || x > 27 || y < 4 || y > 27 || x is 15 or 16;
                    var warm = Math.Abs(x - 16) + Math.Abs(y - 16) < 11 ? 0xFFF2B8 : 0xF2C46D;
                    color.Set(x, y, frame ? 0x4A3A33 : warm);
                    if (!frame) glow.Set(x, y, warm);
                }
                break;
        }
        return (color, glow);
    }

    /// <summary>Fond moucheté en pixels de 2×2 à partir de quatre teintes.</summary>
    private static void Grain(Image32 image, Tile tile, int main, int light, int dark, int rare, int alpha = 255)
    {
        for (var y = 0; y < 32; y++)
        for (var x = 0; x < 32; x++)
        {
            var r = Noise.Hash(100 + (int)tile, x / 2, y / 2, 0) % 16;
            image.Set(x, y, r < 8 ? main : r < 11 ? light : r < 15 ? dark : rare, alpha);
        }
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

    private static void Cracks(Image32 image, Tile tile, int rgb, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var r = Noise.Hash(300 + (int)tile, i, 0, 0);
            int x = (int)(r % 32), y = (int)((r >> 8) % 32);
            for (var k = 0; k < 6; k++)
            {
                image.Set(x, y, rgb);
                x++;
                y += (int)((r >> (16 + k)) & 1);
            }
        }
    }
}
