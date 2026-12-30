namespace Lumera.Core;

/// <summary>Les textures des abysses : blocs, plantes des fonds et icônes des objets.</summary>
public static partial class Textures
{
    private static bool DrawAbyss(Tile tile, Image32 color, Image32 glow)
    {
        if (tile is < Tile.EventailAbyssal or > Tile.IconeSalade) return false;

        void Put(int x, int y, int rgb, bool shine = false, int alpha = 255)
        {
            if (x is < 0 or > 31 || y is < 0 or > 31) return;
            color.Set(x, y, rgb, alpha);
            glow.Set(x, y, shine ? rgb : 0);
        }
        uint Rnd(int a, int b = 0) => Noise.Hash(900 + (int)tile, a, b, 0);
        static int Tone(int rgb, float f) =>
            (Math.Clamp((int)((rgb >> 16) * f), 0, 255) << 16) | (Math.Clamp((int)(((rgb >> 8) & 255) * f), 0, 255) << 8) | Math.Clamp((int)((rgb & 255) * f), 0, 255);
        void Each(Func<int, int, int> paint)
        {
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++) Put(x, y, paint(x, y));
        }
        void Dot(float cx, float cy, float r, int rgb, bool shine = false)
        {
            for (var y = (int)(cy - r); y <= (int)(cy + r); y++)
            for (var x = (int)(cx - r); x <= (int)(cx + r); x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                    Put(x, y, Tone(rgb, x + y < cx + cy - r / 2 ? 1.22f : x + y > cx + cy + r / 2 ? 0.78f : 1), shine);
        }
        void Stem(float x0, float y0, float x1, float y1, float bend, int rgb, int width = 1, bool shine = false)
        {
            var steps = (int)Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) + 1;
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (float)steps;
                var x = x0 + (x1 - x0) * t + MathF.Sin(t * MathF.PI) * bend;
                var y = y0 + (y1 - y0) * t;
                for (var w = 0; w < width; w++) Put((int)MathF.Round(x) + w, (int)MathF.Round(y), w == 0 ? Tone(rgb, 1.15f) : Tone(rgb, 0.8f), shine);
            }
        }

        switch (tile)
        {
            case Tile.EventailAbyssal:
                for (var i = 0; i < 11; i++)
                {
                    var a = -1.25f + i * 0.25f;
                    float x = 16 + MathF.Sin(a) * 15, y = 30 - MathF.Cos(a) * (22 + Rnd(i) % 5);
                    Stem(16, 30, x, y, a * 2, 0x6A48C8);
                    Stem((16 + x) / 2, (30 + y) / 2, x + 3, y + 3, 1, 0x8A62D8);
                    Put((int)x, (int)y, 0xD8C0FF, true);
                }
                for (var r = 9; r <= 19; r += 5)
                    for (var a = -1.2f; a < 1.2f; a += 0.07f) Put((int)(16 + MathF.Sin(a) * r), (int)(30 - MathF.Cos(a) * r), 0x8A62D8);
                Dot(16, 30, 2.5f, 0x3A2468);
                break;
            case Tile.AnemoneMarine:
                for (var i = 0; i < 13; i++)
                {
                    float x = 3 + i * 2.2f, y = 5 + MathF.Abs(i - 6) * 1.6f + Rnd(i) % 4;
                    Stem(15, 26, x, y, ((int)(Rnd(i, 1) % 7) - 3) * 0.9f, i % 2 == 0 ? 0xF07088 : 0xE85A78, 2);
                    Dot(x + 0.5f, y, 1.4f, i % 3 == 0 ? 0xFFF0B0 : 0xFFD0E0, true);
                }
                Dot(16, 27, 5, 0x9A3A62);
                Dot(16, 30, 4, 0x6A2848);
                break;
            case Tile.PlumeDeMer:
                Stem(16, 31, 17, 4, 1.5f, 0xE8E0FF, 2);
                for (var k = 0; k < 11; k++)
                {
                    var y = 7 + k * 2;
                    var len = 4 + (k < 6 ? k : 11 - k);
                    foreach (var s in (int[])[-1, 1])
                    {
                        Stem(17, y, 17 + s * len, y - 3, 0, k % 2 == 0 ? 0x48D8D0 : 0x38B0C8);
                        Put(17 + s * len, y - 3, 0xC8FFF8, true);
                    }
                }
                Dot(17, 4, 2, 0xF0FFFF, true);
                break;
            case Tile.VersTubes:
                foreach (var (x, top) in ((int, int)[])[(6, 12), (12, 5), (19, 9), (25, 15), (15, 17), (9, 21)])
                {
                    Stem(16 + (x - 16) / 3, 31, x, top + 4, 0, 0xD8CCB8, 3);
                    for (var i = 0; i < 9; i++)
                        Stem(x + 1, top + 4, x - 3 + i, top - 2 + Math.Abs(i - 4) / 2, 0, i % 2 == 0 ? 0xE83848 : 0xB82038);
                    Put(x + 1, top - 2, 0xFF9060, true);
                }
                break;
            case Tile.FrondeVarech:
                Stem(16, 31, 16, 0, 2, 0x3A6A30, 2);
                for (var k = 0; k < 5; k++)
                {
                    var y = 27 - k * 6;
                    var side = k % 2 == 0 ? -1 : 1;
                    for (var i = 0; i < 14; i++)
                    {
                        var half = (int)(MathF.Sin(MathF.PI * (i + 1) / 15f) * 3.5f);
                        for (var t = -half; t <= half; t++)
                            Put(16 + side * i + (side > 0 ? 1 : 0), y - i / 2 + t, t == 0 ? 0xB8C860 : Tone(0x5C8A34, t < 0 ? 1.2f : 0.82f));
                    }
                    if (k % 2 == 1) Dot(16 + side * 3, y - 1, 1.5f, 0xE8E070, true);
                }
                break;
            case Tile.TigeVarech:
                Each((x, y) => Tone(x % 8 < 2 ? 0x2E4A26 : x % 8 < 5 ? 0x4A6E30 : 0x5E8438, (Rnd(x, y / 3) % 5 == 0 ? 0.85f : 1) * (y % 16 == 0 ? 0.7f : 1)));
                for (var i = 0; i < 6; i++) Put((int)(Rnd(i, 3) % 32), (int)(Rnd(i, 4) % 32), 0xD8E880, true);
                break;
            case Tile.TigeVarechBout:
                Each((x, y) =>
                {
                    var d = MathF.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f));
                    return d > 13 ? 0x2E4A26 : (int)d % 4 == 0 ? 0x7A9A48 : 0x5E8438;
                });
                break;
            case Tile.BulbeVarech:
                Each((x, y) =>
                {
                    var d = MathF.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f));
                    return d < 8 ? 0xFFF4A8 : d < 12 ? 0xD8E060 : (x + y) % 7 == 0 ? 0x6E8C30 : 0x98B040;
                });
                for (var y = 4; y < 28; y++)
                for (var x = 4; x < 28; x++)
                    if ((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f) < 81) glow.Set(x, y, 0xE8E080);
                break;
            case Tile.CorailCerveau:
                Each((x, y) =>
                {
                    var wave = MathF.Sin(x * 0.55f + MathF.Sin(y * 0.4f) * 2.6f) + MathF.Sin(y * 0.6f + MathF.Cos(x * 0.33f) * 2.2f);
                    var groove = MathF.Abs(wave) < 0.45f;
                    return Tone(groove ? 0x8A4A68 : 0xD88A9A, (Rnd(x, y) % 9 == 0 ? 0.9f : 1) * (!groove && wave > 1 ? 1.14f : 1));
                });
                break;
            case Tile.CorailLueur:
                Each((x, y) => Tone(0x2A5A8A, Rnd(x / 3, y / 3) % 4 == 0 ? 1.25f : Rnd(x / 2, y / 2) % 3 == 0 ? 0.82f : 1));
                for (var i = 0; i < 12; i++)
                {
                    int x = 3 + (int)(Rnd(i, 1) % 26), y = 3 + (int)(Rnd(i, 2) % 26);
                    Dot(x, y, 1.6f + Rnd(i, 5) % 2, i % 3 == 0 ? 0xFFD078 : 0x78F0E8, true);
                    Put(x, y, 0xF8FFFF, true);
                }
                break;
            case Tile.CorailTube:
                Each((x, y) => Tone(x % 6 == 0 ? 0xB04A28 : 0xF08040, y < 3 ? 1.35f : Rnd(x, y / 2) % 7 == 0 ? 0.86f : 1));
                for (var i = 0; i < 10; i++) Put((int)(Rnd(i, 1) % 32), (int)(Rnd(i, 2) % 32), 0xFFE090, true);
                break;
            case Tile.Nacre:
            case Tile.NacreRose:
            {
                var rose = tile == Tile.NacreRose;
                Each((x, y) =>
                {
                    var r = MathF.Sqrt((x - 16f) * (x - 16f) + (y - 44f) * (y - 44f));
                    var band = (int)(r / 3.5f) % 4;
                    var body = rose
                        ? band switch { 0 => 0xF0B8CC, 1 => 0xE8A0C0, 2 => 0xF8D0DC, _ => 0xD890C0 }
                        : band switch { 0 => 0xF0ECE4, 1 => 0xDCE4F0, 2 => 0xF8F4EC, _ => 0xE8DCEC };
                    return Tone(body, (int)r % 7 == 0 ? 0.9f : Rnd(x, y) % 11 == 0 ? 1.06f : 1);
                });
                break;
            }
            case Tile.PerleGeante:
                Each((x, y) =>
                {
                    var d = MathF.Sqrt((x - 11f) * (x - 11f) + (y - 11f) * (y - 11f));
                    return d < 3 ? 0xFFFFFF : d < 9 ? 0xF4F0FF : d < 17 ? 0xD8DCF8 : d < 24 ? 0xC0BCE8 : 0xA8A0D8;
                });
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++) glow.Set(x, y, 0x707890);
                break;
            case Tile.PaveNacre:
                Each((x, y) =>
                {
                    int row = y / 8, cx = (x + row % 2 * 4) % 8, id = (x + row % 2 * 4) / 8 + row * 7;
                    if (y % 8 == 0 || cx == 0) return 0x6A7490;
                    var body = (Rnd(id) % 4) switch { 0 => 0xC8D4E4, 1 => 0xD8D0E4, 2 => 0xC4E0DC, _ => 0xE4E0D8 };
                    return Tone(body, y % 8 == 1 || cx == 1 ? 1.1f : y % 8 == 7 || cx == 7 ? 0.86f : 1);
                });
                break;
            case Tile.BriqueAbysse:
                Each((x, y) =>
                {
                    int row = y / 8, cx = (x + row % 2 * 8) % 16, id = (x + row % 2 * 8) / 16 + row * 5;
                    if (y % 8 == 0 || cx == 0) return 0x141C2C;
                    var body = (Rnd(id) % 3) switch { 0 => 0x2A3A58, 1 => 0x30486A, _ => 0x34405C };
                    return Tone(body, y % 8 == 1 ? 1.22f : y % 8 == 7 || cx == 15 ? 0.8f : Rnd(x, y) % 9 == 0 ? 1.1f : 1);
                });
                for (var i = 0; i < 4; i++) Put((int)(Rnd(i, 1) % 32), (int)(Rnd(i, 2) % 32), 0x58D8C8, true);
                break;
            case Tile.VerreDesFonds:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    if (x < 1 || y < 1 || x > 30 || y > 30) Put(x, y, 0x88C8CC);
                    else if (x + y is 9 or 10 || x + y is 13 && x is > 3 and < 9) Put(x, y, 0xE8FFFF);
                    else Put(x, y, 0, false, 0);
                }
                break;
            case Tile.VoileDAir:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++) Put(x, y, 0, false, 0);
                for (var i = 0; i < 9; i++)
                {
                    float cx = 3 + Rnd(i, 1) % 26, cy = 3 + Rnd(i, 2) % 26, r = 2 + Rnd(i, 3) % 3;
                    for (var a = 0f; a < 6.28f; a += 0.3f) Put((int)MathF.Round(cx + MathF.Cos(a) * r), (int)MathF.Round(cy + MathF.Sin(a) * r), 0x90E8F8, true);
                    Put((int)(cx - r / 2), (int)(cy - r / 2), 0xFFFFFF, true);
                }
                for (var i = 0; i < 32; i += 2) { Put(i, 0, 0xB8F4FF, true); Put(i + 1, 31, 0xB8F4FF, true); Put(0, i + 1, 0xB8F4FF, true); Put(31, i, 0xB8F4FF, true); }
                break;
            case Tile.LampeNacre:
                Each((x, y) =>
                {
                    var d = MathF.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f));
                    if (x < 3 || y < 3 || x > 28 || y > 28) return Tone(0xE4DCEC, x < 2 || y < 2 ? 1.1f : 0.85f);
                    return d < 6 ? 0xFFFFF4 : d < 10 ? 0xD8FFF8 : (MathF.Atan2(y - 15.5f, x - 15.5f) * 4 % 2 + 2) % 2 < 0.6f ? 0xF0C8E0 : 0x8CD0D8;
                });
                for (var y = 3; y < 29; y++)
                for (var x = 3; x < 29; x++) glow.Set(x, y, (x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f) < 100 ? 0xF0FFF8 : 0x508890);
                break;
            case Tile.Cheminee:
            case Tile.ChemineeBouche:
                Each((x, y) => Tone(0x2A2630, Rnd(x / 3 + y / 7, y / 4) % 4 == 0 ? 1.4f : Rnd(x, y) % 5 == 0 ? 0.75f : 1));
                for (var i = 0; i < 26; i++) Put((int)(Rnd(i, 1) % 32), (int)(Rnd(i, 2) % 32), i % 3 == 0 ? 0xC8A838 : 0x6A4A38);
                if (tile == Tile.ChemineeBouche)
                {
                    Dot(16, 16, 10, 0x8A3A20);
                    Dot(16, 16, 7, 0xF07020, true);
                    Dot(16, 16, 3.5f, 0xFFD860, true);
                }
                else
                    for (var y = 0; y < 14; y++)
                        Put(9 + (int)(MathF.Sin(y * 0.6f) * 2) + (int)(Rnd(y, 6) % 2), y, 0xF07820, true);
                break;
            case Tile.BoisEpave:
                Each((x, y) =>
                {
                    var plank = y / 8;
                    if (y % 8 == 0 || (x + plank * 11) % 32 == 0) return 0x1C1410;
                    return Tone((Rnd(plank) % 3) switch { 0 => 0x5A4434, 1 => 0x4C3A30, _ => 0x60503C }, Rnd(x / 6, y) % 5 == 0 ? 0.82f : y % 8 == 1 ? 1.15f : 1);
                });
                for (var i = 0; i < 6; i++) Dot(3 + Rnd(i, 1) % 26, 3 + Rnd(i, 2) % 26, 1.5f, i % 2 == 0 ? 0xC8C0B0 : 0x4A7A58);
                Put(4, 3, 0x909098); Put(27, 11, 0x909098); Put(7, 27, 0x909098);
                break;
            case Tile.IconePerle:
                Dot(16, 17, 8, 0xE8E4FF, true);
                Dot(13, 14, 2.5f, 0xFFFFFF, true);
                break;
            case Tile.IconeEncre:
                Dot(16, 20, 8, 0x241838);
                Dot(16, 11, 3, 0x241838);
                Stem(16, 4, 16, 12, 1, 0x3A2A58, 2);
                Dot(13, 18, 2, 0x8A78C8);
                break;
            case Tile.IconeEpine:
                for (var i = 0; i < 5; i++) Stem(10 + i, 24 - i, 24 + i % 2 * 3 - 2, 4 + i * 2, -1, i % 2 == 0 ? 0x8A48A8 : 0xC878D0, 1);
                Dot(10, 24, 4, 0x4A2868);
                break;
            case Tile.IconeCoeur:
                Dot(16, 17, 9, 0x3A2A30);
                Dot(16, 17, 6, 0xF06020, true);
                Dot(15, 15, 2.5f, 0xFFE070, true);
                Stem(12, 10, 9, 5, 0, 0x5A4048, 2);
                Stem(20, 10, 23, 6, 0, 0x5A4048, 2);
                break;
            case Tile.IconeConque:
            case Tile.IconeGrandeConque:
            {
                var great = tile == Tile.IconeGrandeConque;
                for (var i = 0; i < 26; i++)
                {
                    var t = i / 25f;
                    Dot(7 + t * 16, 25 - t * 14, 1.5f + t * (great ? 7.5f : 6), i % 5 < 2 ? (great ? 0xF0B040 : 0xE8A0C0) : 0xF8E8E0);
                }
                Dot(23, 13, great ? 4 : 3, great ? 0x58F0E0 : 0x60B8E8, true);
                Dot(27, 5, 2, 0xC8F8FF, true);
                Dot(22, 3, 1.2f, 0xC8F8FF, true);
                if (great) Dot(30, 10, 1.4f, 0xC8F8FF, true);
                break;
            }
            case Tile.IconeDoublon:
                Dot(16, 16, 10, 0xD8A838);
                Dot(16, 16, 7, 0xF0C850);
                for (var a = 0f; a < 6.28f; a += 0.35f) Put((int)(16 + MathF.Cos(a) * 5), (int)(16 + MathF.Sin(a) * 5), 0x9A7020);
                Stem(16, 12, 16, 20, 0, 0x9A7020, 2);
                Put(12, 10, 0xFFFFE0, true);
                break;
            case Tile.IconeSalade:
                Dot(16, 24, 10, 0x8A6A50);
                for (var y = 6; y < 22; y++)
                for (var x = 4; x < 28; x++) if (color.Rgba[(y * 32 + x) * 4 + 3] > 0) Put(x, y, 0, false, 0);
                for (var i = 0; i < 26; i++) Dot(7 + Rnd(i, 1) % 18, 15 + Rnd(i, 2) % 8, 2.4f, i % 3 == 0 ? 0x88B848 : 0x4A8A3A);
                for (var i = 0; i < 6; i++) Put(8 + (int)(Rnd(i, 3) % 16), 14 + (int)(Rnd(i, 4) % 7), 0xF0FFF8, true);
                break;
        }
        return true;
    }
}
