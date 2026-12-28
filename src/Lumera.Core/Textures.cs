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
                Sparks(color, glow, tile, 34, 0x38E8D0);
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
        if (tile >= Tile.Lunargent) DrawMore(tile, color, glow);
        return (color, glow);
    }

    private static void DrawMore(Tile tile, Image32 color, Image32 glow)
    {
        void Ore(int main, int shine)
        {
            Grain(color, tile, 0x7E8089, 0x898C95, 0x72747E, 0x93969E);
            for (var i = 0; i < 9; i++)
            {
                var r = Noise.Hash(400 + (int)tile, i, 0, 0);
                int x = 2 + (int)(r % 26), y = 2 + (int)((r >> 8) % 26);
                for (var dy = 0; dy < 4; dy++)
                for (var dx = 0; dx < 4; dx++)
                {
                    if ((dx is 0 or 3) && (dy is 0 or 3)) continue;
                    var c = dx + dy < 3 ? shine : main;
                    color.Set(x + dx, y + dy, c);
                    glow.Set(x + dx, y + dy, main);
                }
            }
        }

        // Objets : dessinés sur fond transparent.
        void Stick()
        {
            for (var i = 0; i < 22; i++)
            {
                color.Set(5 + i, 27 - i, 0xA08569);
                color.Set(6 + i, 27 - i, 0x7C5D43);
                color.Set(6 + i, 28 - i, 0x5C3F33);
            }
        }
        void Pickaxe(int head)
        {
            Stick();
            for (var i = -10; i <= 10; i++)
            for (var t = 0; t < 4 - Math.Abs(i) / 5; t++)
            {
                // Arc perpendiculaire au manche.
                var bend = i * i / 22;
                color.Set(21 + i - bend + t, 9 + i + bend - t, head);
                color.Set(21 + i - bend + t, 10 + i + bend - t, head);
            }
        }
        void Axe(int head)
        {
            Stick();
            for (var y = 0; y < 11; y++)
            for (var x = 0; x < 9 - Math.Abs(y - 5) / 2; x++)
                color.Set(14 + x + y / 3, 4 + y - x / 3, x > 6 - Math.Abs(y - 5) / 2 ? 0xF5ECD9 : head);
        }

        void Plank(int x0, int y0, int x1, int y1)
        {
            for (var y = y0; y < y1; y++)
            for (var x = x0; x < x1; x++)
                color.Set(x, y, y == y0 ? 0xDDB98C : x == x1 - 1 || y == y1 - 1 ? 0x7C5D43 : 0xC79F74);
        }
        void Crop(int height, int stem, int head, int blades)
        {
            for (var b = 0; b < blades; b++)
            {
                var r = Noise.Hash(500 + (int)tile, b, 0, 0);
                int x = 3 + b * 26 / blades + (int)(r % 3), top = 31 - height + (int)((r >> 4) % 5);
                for (var y = 31; y > top; y--)
                {
                    var ear = y < top + Math.Max(3, height / 4);
                    color.Set(x, y, ear ? head : stem);
                    color.Set(x + 1, y, ear ? head : stem);
                    if (ear && y % 2 == 0) color.Set(x + 2, y, head);
                }
            }
        }
        void Berry(int cx, int cy, int size)
        {
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                if (Math.Pow(x - (size - 1) / 2.0, 2) + Math.Pow(y - (size - 1) / 2.0, 2) > size * size / 4.0) continue;
                var shine = x < size / 2 && y < size / 2;
                color.Set(cx + x - size / 2, cy + y - size / 2, shine ? 0xFFE9A8 : 0xF0A03C);
                glow.Set(cx + x - size / 2, cy + y - size / 2, 0xF0A03C);
            }
        }

        switch (tile)
        {
            case Tile.Lunargent: Ore(0x4AA8FF, 0xCDE9FF); break;
            case Tile.AmbreBraise: Ore(0xF08A2E, 0xFFD27A); break;
            case Tile.EtabliDessus:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var edge = x < 3 || x > 28 || y < 3 || y > 28;
                    var line = x is 15 or 16 || y is 15 or 16;
                    color.Set(x, y, edge ? 0x5C3F33 : line ? 0x8A6A4C : 0xC79F74);
                }
                break;
            case Tile.EtabliCote:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var leg = x < 5 || x > 26;
                    color.Set(x, y, y < 6 ? 0x8A6A4C : leg ? 0x5C3F33 : Noise.Hash(7, x, y / 6, 0) % 3 == 0 ? 0xB89068 : 0xC79F74);
                }
                break;
            case Tile.Baton: Stick(); break;
            case Tile.PiocheBois: Pickaxe(0xC79F74); break;
            case Tile.PiochePierre: Pickaxe(0x93969E); break;
            case Tile.PiocheLunargent: Pickaxe(0x4AA8FF); break;
            case Tile.HacheBois: Axe(0xC79F74); break;
            case Tile.HachePierre: Axe(0x93969E); break;
            case Tile.Labour or Tile.LabourHumide:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var furrow = y % 8 < 3;
                    var wet = tile == Tile.LabourHumide;
                    color.Set(x, y, furrow ? (wet ? 0x2E1F1A : 0x4A3128) : (wet ? 0x4A332B : 0x7A5542));
                }
                break;
            case Tile.BleSauvage: Crop(16, 0x8FA86A, 0xD9C77A, 5); break;
            case Tile.Pousse: Crop(7, 0x6FBF63, 0x8FD97A, 5); break;
            case Tile.BleJeune: Crop(17, 0x6FBF63, 0xB9D97A, 6); break;
            case Tile.BleMur: Crop(27, 0xC9A94E, 0xF2E4BC, 7); break;
            case Tile.FourDessus:
                Grain(color, tile, 0x72747E, 0x7E8089, 0x63656F, 0x898C95);
                break;
            case Tile.FourCote:
                Grain(color, tile, 0x72747E, 0x7E8089, 0x63656F, 0x898C95);
                for (var y = 16; y < 28; y++)
                for (var x = 8; x < 24; x++)
                {
                    var ember = y > 22 && Noise.Hash(9, x / 2, y / 2, 0) % 2 == 0;
                    color.Set(x, y, ember ? 0xF08A2E : 0x1F1A22);
                    if (ember) glow.Set(x, y, 0xF08A2E);
                }
                break;
            case Tile.Verre:
                for (var i = 0; i < 32; i++)
                    foreach (var edge in (int[])[0, 1, 30, 31])
                    {
                        color.Set(i, edge, 0xCDE9FF);
                        color.Set(edge, i, 0xCDE9FF);
                    }
                for (var i = 0; i < 8; i++)
                {
                    color.Set(6 + i, 14 - i, 0xF5FBFF);
                    color.Set(18 + i / 2, 26 - i / 2, 0xF5FBFF);
                }
                break;
            case Tile.Porte:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var frame = x < 3 || x > 28 || y < 3 || y > 28;
                    var window = x is > 8 and < 23 && y is > 5 and < 13;
                    var knob = x is > 22 and < 26 && y is > 16 and < 20;
                    color.Set(x, y, knob ? 0x38E8D0 : window ? 0x2B2F55 : frame || x % 8 == 7 ? 0x7C5D43 : 0xB89068);
                    if (knob) glow.Set(x, y, 0x38E8D0);
                }
                break;
            case Tile.BuissonBaies:
                for (var y = 10; y < 32; y++)
                for (var x = 3; x < 29; x++)
                    if ((x - 16) * (x - 16) + (y - 22) * (y - 22) < 140 && Noise.Hash(10, x / 2, y / 2, 0) % 4 != 0)
                        color.Set(x, y, Noise.Hash(11, x, y, 0) % 2 == 0 ? 0x2F7F68 : 0x38916A);
                foreach (var (bx, by) in ((int, int)[])[(9, 18), (20, 15), (15, 24), (23, 24)])
                    Berry(bx, by, 4);
                break;
            case Tile.Houe:
                Stick();
                for (var i = 0; i < 12; i++)
                for (var t = 0; t < 3; t++)
                    color.Set(14 + i, 4 + t + i / 3, 0x93969E);
                break;
            case Tile.Arrosoir:
                for (var y = 12; y < 28; y++)
                for (var x = 8; x < 22; x++) color.Set(x, y, x < 11 ? 0xCDE9FF : 0x4AA8FF);
                for (var i = 0; i < 10; i++)
                {
                    color.Set(21 + i, 20 - i, 0x4AA8FF);
                    color.Set(21 + i, 21 - i, 0x4AA8FF);
                    color.Set(9 + i, 7 + Math.Abs(i - 5) / 2, 0x7C5D43);
                    color.Set(9 + i, 8 + Math.Abs(i - 5) / 2, 0x7C5D43);
                }
                break;
            case Tile.Graines:
                foreach (var (sx, sy) in ((int, int)[])[(8, 10), (18, 8), (13, 17), (22, 18), (9, 23), (19, 25)])
                    for (var k = 0; k < 4; k++)
                    {
                        color.Set(sx + k, sy + k / 2, 0xF2E4BC);
                        color.Set(sx + k, sy + 1 + k / 2, 0xC9A94E);
                    }
                break;
            case Tile.Ble: Crop(27, 0xC9A94E, 0xF2E4BC, 3); break;
            case Tile.Baie:
                Berry(12, 16, 12);
                Berry(19, 12, 8);
                break;
            case Tile.CoffreCote or Tile.CoffreDessus:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var band = x < 3 || x > 28 || y < 3 || y > 28 || (tile == Tile.CoffreCote && y is 11 or 12);
                    color.Set(x, y, band ? 0x5C3F33 : x % 8 == 7 ? 0x8A6A4C : 0xB89068);
                }
                if (tile == Tile.CoffreCote)
                    for (var y = 10; y < 17; y++)
                    for (var x = 14; x < 18; x++) color.Set(x, y, 0x38E8D0);
                break;
            case Tile.LitDessus:
                Grain(color, tile, 0x6E5A9E, 0x7A66AA, 0x624F90, 0x8A76BA);
                for (var y = 3; y < 11; y++)
                for (var x = 4; x < 28; x++) color.Set(x, y, 0xF5ECD9);
                break;
            case Tile.IconeDalle: Plank(3, 18, 29, 27); break;
            case Tile.IconeEscalier:
                Plank(3, 18, 29, 29);
                Plank(16, 6, 29, 18);
                break;
            case Tile.IconeTable:
                Plank(2, 7, 30, 12);
                Plank(14, 12, 18, 29);
                break;
            case Tile.IconeChaise:
                Plank(8, 17, 24, 21);
                Plank(14, 21, 18, 30);
                Plank(20, 3, 24, 17);
                break;
            case Tile.Autel:
                Grain(color, tile, 0xC9C3DA, 0xBDB6D0, 0xD6D1E6, 0xAFA8C4);
                for (var i = 0; i < 32; i++)
                {
                    var (x, y) = ((int)(15.5 + 9 * Math.Cos(i * Math.Tau / 32)), (int)(15.5 + 9 * Math.Sin(i * Math.Tau / 32)));
                    color.Set(x, y, 0x38E8D0);
                    glow.Set(x, y, 0x38E8D0);
                }
                for (var y = 13; y < 19; y++)
                for (var x = 13; x < 19; x++)
                {
                    color.Set(x, y, 0x9B6CFF);
                    glow.Set(x, y, 0x9B6CFF);
                }
                break;
            case Tile.Lueur:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var c = (x + y) % 4 < 2 ? 0xDFFFF8 : 0xA8F5E8;
                    color.Set(x, y, c);
                    glow.Set(x, y, c);
                }
                break;
            case Tile.Mousse:
                Grain(color, tile, 0x1F7A78, 0x268A86, 0x1A6A6C, 0x3A9C92);
                Sparks(color, glow, tile, 34, 0x38E8D0);
                break;
            case Tile.HerbeBrume:
                Grain(color, tile, 0x9FC4D6, 0xB2D3E2, 0x8CB2C8, 0xD4EAF2);
                Sparks(color, glow, tile, 8, 0xCDE9FF);
                break;
            case Tile.BrumeCote:
                Grain(color, tile, 0x6F7F9C, 0x7C8CA8, 0x63728F, 0x8E9CB6);
                for (var x = 0; x < 32; x++)
                for (var y = 0; y < 4 + (int)(Noise.Hash(52, x / 2, 0, 0) % 6); y++)
                    color.Set(x, y, Noise.Hash(53, x, y, 0) % 3 == 0 ? 0xB2D3E2 : 0x9FC4D6);
                break;
            case Tile.RocheBrume:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    // Des fissures verticales, qui étirent les aiguilles.
                    var v = Noise.Hash(54, x / 3, y / 13, 0) % 4;
                    color.Set(x, y, Noise.Hash(55, x / 7, y / 9, 0) % 7 == 0 && x % 7 == 3 ? 0x576683
                        : v == 0 ? 0x7C8CA8 : v == 1 ? 0x6F7F9C : 0x76869F);
                }
                break;
            case Tile.AiguillesPin:
                Grain(color, tile, 0x2F6E78, 0x3C848C, 0x255A66, 0x8FC9D4);
                break;
            case Tile.MousseCote:
                Grain(color, tile, 0x5C4036, 0x6A4A3E, 0x4E362E, 0x785546);
                for (var x = 0; x < 32; x++)
                for (var y = 0; y < 5 + (int)(Noise.Hash(30, x / 2, 0, 0) % 7); y++)
                    color.Set(x, y, Noise.Hash(31, x, y, 0) % 3 == 0 ? 0x3A9C92 : 0x1F7A78);
                break;
            case Tile.VouteCote:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var stripe = Noise.Hash(32, x / 3, y / 11, 0) % 3;
                    color.Set(x, y, stripe == 0 ? 0x4E3E52 : stripe == 1 ? 0x5C4A60 : 0x443648);
                    if (x != 9 || Noise.Hash(33, x, y / 2, 0) % 3 == 0) continue;
                    color.Set(x, y, 0x9B6CFF);
                    glow.Set(x, y, 0x9B6CFF);
                }
                break;
            case Tile.VouteBout:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var ring = Math.Max(Math.Abs(x * 2 - 31), Math.Abs(y * 2 - 31)) / 2;
                    color.Set(x, y, ring >= 13 ? 0x4E3E52 : ring % 4 < 2 ? 0x9C7E9A : 0x866A86);
                }
                break;
            case Tile.FeuillageVoute:
                Grain(color, tile, 0x26606E, 0x31757E, 0x1E4E62, 0x44518C);
                Sparks(color, glow, tile, 26, 0x38E8D0);
                break;
            case Tile.Liane:
                for (var y = 0; y < 32; y++)
                {
                    var x = 15 + (int)Math.Round(3 * Math.Sin(y * Math.Tau / 32));
                    color.Set(x, y, 0x2F7F68);
                    color.Set(x + 1, y, 0x3E9E7A);
                    if (y % 8 != 3) continue;
                    var side = y % 16 == 3 ? -1 : 1;
                    for (var k = 1; k <= 5; k++) color.Set(x + side * k, y + k / 3, 0x47A873);
                }
                break;
            case Tile.LanternePendante:
                for (var y = 0; y < 32; y++)
                {
                    if (y < 12) color.Set(16, y, 0x3E9E7A);
                    for (var x = 0; x < 32; x++)
                    {
                        var d = (x - 16) * (x - 16) + (y - 20) * (y - 20) * 2 / 3;
                        if (d > 56) continue;
                        var c = d < 18 ? 0xFFF2B8 : 0xC79BFF;
                        color.Set(x, y, c);
                        glow.Set(x, y, c);
                    }
                }
                break;
            case Tile.Nectar:
                for (var y = 6; y < 29; y++)
                for (var x = 0; x < 32; x++)
                {
                    var half = y < 12 ? 3 : Math.Min(9, y - 8);
                    if (Math.Abs(x - 16) > half || (y > 26 && Math.Abs(x - 16) > half - 2)) continue;
                    color.Set(x, y, y < 9 ? 0x8A634A : y > 15 ? 0xC79BFF : 0xD6D3EA);
                    if (y > 15) glow.Set(x, y, 0xC79BFF);
                }
                break;
            case Tile.Cape:
                for (var y = 4; y < 30; y++)
                for (var x = 0; x < 32; x++)
                {
                    var half = 4 + (y - 4) / 2;
                    if (Math.Abs(x - 16) > half || (y > 25 && x % 5 < 2)) continue;
                    var edge = Math.Abs(x - 16) == half || y == 4;
                    color.Set(x, y, edge ? 0x38E8D0 : x % 6 == 0 ? 0x1E4E62 : 0x2B6A7A);
                    if (edge) glow.Set(x, y, 0x38E8D0);
                }
                break;
            case Tile.GresAmbre:
            case Tile.GresRose:
            case Tile.GresSombre:
                var (main, light, joint) = tile == Tile.GresAmbre ? (0xC9713A, 0xD98548, 0xB5602F)
                    : tile == Tile.GresRose ? (0xC4687A, 0xD57C8C, 0xAE576A) : (0x6E3A40, 0x7C454A, 0x5C2F37);
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var band = Noise.Hash(40, x / 9, y / 3, (int)tile) % 3;
                    color.Set(x, y, y % 11 == 10 ? joint : band == 1 ? light : main);
                }
                if (tile == Tile.GresSombre) Sparks(color, glow, tile, 6, 0xFF8A4A);
                break;
            case Tile.SableAmbre:
                Grain(color, tile, 0xD99A55, 0xE5AA66, 0xCB8A48, 0xEDB978);
                Sparks(color, glow, tile, 5, 0xFF7FA8);
                break;
            case Tile.RonceBraise:
                for (var branch = 0; branch < 5; branch++)
                {
                    var r = Noise.Hash(41, branch, 0, 0);
                    var lean = (int)(r % 13) - 6;
                    for (var i = 0; i < 24; i++)
                    {
                        var x = 16 + lean * i / 12 + (i / 5 % 2);
                        color.Set(x, 31 - i, 0x6E3A40);
                        if (i % 6 != 4) continue;
                        color.Set(x + (branch % 2 == 0 ? 2 : -2), 31 - i, 0xFF8A4A);
                        glow.Set(x + (branch % 2 == 0 ? 2 : -2), 31 - i, 0xFF8A4A);
                        color.Set(x + (branch % 2 == 0 ? 1 : -1), 31 - i, 0x9C5A4A);
                    }
                }
                break;
            case Tile.Baume:
                for (var y = 10; y < 28; y++)
                for (var x = 6; x < 27; x++)
                {
                    var d = (x - 16) * (x - 16) + (y - 20) * (y - 20) * 2;
                    if (d > 100) continue;
                    color.Set(x, y, y < 16 ? 0xE3CF9C : 0x9C5A4A);
                    if (y < 16 && d < 60) glow.Set(x, y, 0xFF8A4A);
                }
                break;
            case Tile.Cristal:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    // Des facettes larges et irrégulières, bordées de clair.
                    int u = (x + y / 2) / 9, v = (y - x / 3 + 32) / 11;
                    var facet = Noise.Hash(60, u, v, 0) % 3;
                    var edge = (x + y / 2) % 9 == 0 && Noise.Hash(61, u, v, 0) % 2 == 0;
                    color.Set(x, y, edge ? 0xBFF6FF : facet == 0 ? 0x4AB4DA : facet == 1 ? 0x6D6AD0 : 0x5292E8);
                    if (edge) glow.Set(x, y, 0x8FFFF0);
                    else if (facet == 1) glow.Set(x, y, 0x3A2A80);
                }
                break;
            case Tile.ChampignonPhare:
                for (var y = 6; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var cap = y < 17 && (x - 16) * (x - 16) + (y - 17) * (y - 17) * 2 < 196;
                    var stem = y >= 17 && Math.Abs(x - 16) < 3;
                    if (!cap && !stem) continue;
                    var c = stem ? 0xC9C3DA : (x + y * 3) % 11 == 0 ? 0xFFFFFF : 0xD65CC0;
                    color.Set(x, y, c);
                    if (cap) glow.Set(x, y, c);
                }
                break;
            case Tile.Lave:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    // Surtout orangée, avec de rares croûtes sombres et éclats clairs.
                    var patch = Noise.Hash(50, x / 5, y / 5, 0) % 9;
                    var grain = Noise.Hash(51, x / 2, y / 2, 0) % 3;
                    var c = patch == 0 ? 0xC2472A : patch == 1 ? 0xF7A23C : grain == 0 ? 0xE2642C : 0xE86E2E;
                    color.Set(x, y, c);
                    glow.Set(x, y, c);
                }
                break;
            case Tile.Rappel:
                for (var y = 4; y < 29; y++)
                for (var x = 0; x < 32; x++)
                {
                    var half = 9 - Math.Abs(y - 16) * 2 / 3;
                    if (Math.Abs(x - 16) > half) continue;
                    var edge = Math.Abs(x - 16) >= half - 1;
                    color.Set(x, y, edge ? 0xD6D3EA : x < 16 ? 0x38E8D0 : 0x9B6CFF);
                    if (!edge) glow.Set(x, y, x < 16 ? 0x38E8D0 : 0x9B6CFF);
                }
                break;
            case Tile.Ragout:
                for (var y = 10; y < 29; y++)
                for (var x = 3; x < 30; x++)
                {
                    var d = (x - 16) * (x - 16) + (y - 14) * (y - 14) * 2;
                    if (y >= 16 && d < 220) color.Set(x, y, 0x8A634A);
                    else if (y < 18 && (x - 16) * (x - 16) + (y - 15) * (y - 15) * 9 < 150)
                        color.Set(x, y, (x * 3 + y) % 7 < 2 ? 0xD65CC0 : 0xF2A446);
                }
                break;
            case Tile.LanternePerdue:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var frame = x % 15 < 3 || y % 15 < 3;
                    var c = frame ? 0x6E3A40 : 0x8FFFF0;
                    color.Set(x, y, c);
                    if (!frame) glow.Set(x, y, c);
                }
                break;
            case Tile.Vase:
                Grain(color, tile, 0x1B2440, 0x222D4E, 0x151C33, 0x2E3C62);
                break;
            case Tile.Nenuphar:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var d = Math.Sqrt((x - 15.5) * (x - 15.5) + (y - 15.5) * (y - 15.5));
                    var petal = d < 7;
                    color.Set(x, y, petal ? (d < 3 ? 0xFFF2C0 : 0xF2A6E8) : (x * 3 + y) % 11 < 2 ? 0x3FA88C : 0x2B7A6C);
                    if (petal) glow.Set(x, y, d < 3 ? 0xFFF2C0 : 0xC878C0);
                }
                break;
            case Tile.Roseau:
                for (var stem = 0; stem < 6; stem++)
                {
                    var x = 3 + stem * 5;
                    var top = 3 + (int)(Noise.Hash(60, stem, 0, 0) % 12);
                    for (var y = top; y < 32; y++) color.Set(x + (y < 14 && stem % 2 == 0 ? 1 : 0), y, y % 9 == 0 ? 0x8AB878 : 0x5E9468);
                    for (var y = top; y < top + 5; y++)
                    for (var w = -1; w <= 0; w++)
                        color.Set(x + w + (stem % 2 == 0 ? 1 : 0), y, 0xB58AE0);
                }
                break;
            case Tile.Poisson:
            case Tile.PoissonGrille:
                var (flank, fin) = tile == Tile.Poisson ? (0x9FD0F0, 0x6A7AE0) : (0xC98A4A, 0x7A4A2A);
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var body = (x - 14) * (x - 14) / 100.0 + (y - 16) * (y - 16) / 36.0 <= 1;
                    var tail = x is > 22 and < 30 && Math.Abs(y - 16) <= x - 22;
                    if (body) color.Set(x, y, (x + y) % 5 == 0 ? fin : flank);
                    else if (tail) color.Set(x, y, fin);
                    if (x is 7 or 8 && y is 14 or 15) color.Set(x, y, 0x141830);
                }
                break;
            case Tile.Filet:
                for (var y = 2; y < 24; y++)
                for (var x = 6; x < 27; x++)
                {
                    var d = (x - 16) * (x - 16) + (y - 12) * (y - 12);
                    if (d is <= 100 and > 72) color.Set(x, y, 0xC9AE7A);
                    else if (d <= 72 && ((x + y) % 5 == 0 || (x - y + 40) % 5 == 0)) color.Set(x, y, 0xE8E2CF);
                }
                for (var i = 0; i < 12; i++) { color.Set(9 - i / 2, 19 + i, 0x7E5A3A); color.Set(10 - i / 2, 19 + i, 0x7E5A3A); }
                break;
            case Tile.Ecaille:
                for (var y = 4; y < 29; y++)
                {
                    var half = y < 16 ? y - 3 : (29 - y) * 3 / 4 + 1;
                    for (var x = 16 - half; x <= 16 + half; x++)
                    {
                        var edge = Math.Abs(x - 16) >= half - 1;
                        color.Set(x, y, edge ? 0x6E101C : (x + y) % 7 < 2 ? 0xD8505A : 0xB02230);
                        if (!edge && (x + y) % 7 < 2) glow.Set(x, y, 0xD8505A);
                    }
                }
                break;
            case Tile.Talisman:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var d = Math.Sqrt((x - 16) * (x - 16) + (y - 19) * (y - 19));
                    if (d < 10) color.Set(x, y, d > 7 ? 0x9FB4C8 : d > 3 ? 0xB02230 : 0xFFB648);
                    if (d < 3) glow.Set(x, y, 0xFFB648);
                    if (y < 10 && Math.Abs(Math.Abs(x - 16) - (10 - y) / 2 - 1) < 1) color.Set(x, y, 0x9FB4C8);
                }
                break;
            case Tile.Duvet:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    double dx = x - 15.5, dy = y - 17;
                    var edge = 11 + 2.2 * Math.Sin(Math.Atan2(dy, dx) * 7);
                    var d = Math.Sqrt(dx * dx + dy * dy);
                    color.Set(x, y, (x + y) % 5 == 0 ? 0xCBBBDD : 0xEDE3F2, d < edge ? 255 : 0);
                }
                break;
            case Tile.Galette:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var d = (x - 16) * (x - 16) + (y - 17) * (y - 17) * 2;
                    if (d < 170) color.Set(x, y, d > 110 ? 0xA9783F : Noise.Hash(12, x / 3, y / 3, 0) % 5 == 0 ? 0xB98A4A : 0xDDB46E);
                }
                break;
        }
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
