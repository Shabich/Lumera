namespace Lumera.Core;

/// <summary>Les plantes de décor et la roche des îles.</summary>
public static partial class Textures
{
    private static bool DrawFlora(Tile tile, Image32 color, Image32 glow)
    {
        if (tile < Tile.Fougere) return false;
        uint Rnd(int a, int b = 0) => Dice(tile, 80, a, b);

        void Put(int x, int y, int rgb, bool shine = false)
        {
            if (x is < 0 or > 31 || y is < 0 or > 31) return;
            color.Set(x, y, rgb);
            if (shine) glow.Set(x, y, rgb);
        }
        void Dot(float cx, float cy, float r, int rgb, bool shine = false)
        {
            for (var y = (int)(cy - r) - 1; y <= cy + r + 1; y++)
            for (var x = (int)(cx - r) - 1; x <= cx + r + 1; x++)
            {
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                Put(x, y, Tone(rgb, x + y < cx + cy - r / 2 ? 1.22f : x + y > cx + cy + r / 2 ? 0.8f : 1), shine);
            }
        }
        // Une tige courbe : elle part d'un point, monte vers un autre en s'infléchissant.
        void Stem(float x0, float y0, float x1, float y1, float bend, int rgb, int width = 1, bool shine = false)
        {
            for (var i = 0; i <= 40; i++)
            {
                var t = i / 40f;
                var x = x0 + (x1 - x0) * t + bend * 4 * t * (1 - t);
                var y = y0 + (y1 - y0) * t * (2 - t);
                for (var w = 0; w < width; w++) Put((int)MathF.Round(x) + w, (int)MathF.Round(y), w == 0 ? Tone(rgb, 1.15f) : Tone(rgb, 0.8f), shine);
            }
        }

        // Une palme : une nervure courbe et des folioles de chaque côté, qui raccourcissent vers la pointe.
        void Frond(float x0, float y0, float x1, float y1, float arch, int rgb, int leaflet, int tip, bool shineTip)
        {
            for (var i = 0; i <= 24; i++)
            {
                var t = i / 24f;
                var x = x0 + (x1 - x0) * t;
                var y = y0 + (y1 - y0) * t - arch * 4 * t * (1 - t);
                Put((int)x, (int)y, Tone(rgb, 1.25f));
                var half = (int)MathF.Round(leaflet * (1 - t) + 1);
                if (i % 3 != 0) continue;
                for (var k = 1; k <= half; k++)
                {
                    var end = k >= half - 1;
                    Put((int)x + k / 2, (int)y - k, end ? tip : rgb, end && shineTip);
                    Put((int)x + k / 2, (int)y + k, end ? tip : Tone(rgb, 0.78f), end && shineTip);
                    Put((int)x + k / 2 + 1, (int)y + k, Tone(rgb, 0.9f));
                }
            }
        }

        switch (tile)
        {
            case Tile.Fougere:
                Frond(15, 31, 2, 18, 9, 0x2F8A62, 4, 0x58C48A, false);
                Frond(17, 31, 30, 17, 9, 0x2A7C5C, 4, 0x58C48A, false);
                Frond(15, 31, 8, 7, 4, 0x3A9C6C, 4, 0x8FE8B0, true);
                Frond(17, 31, 24, 9, 4, 0x34906A, 4, 0x8FE8B0, true);
                Frond(16, 31, 17, 3, 0, 0x45AE78, 5, 0xB8FFD0, true);
                break;
            case Tile.FleurEtoile:
                for (var f = 0; f < 4; f++)
                {
                    int x = 5 + f * 7 + (int)(Rnd(f) % 3), y = 8 + (int)(Rnd(f, 1) % 13);
                    Stem(16, 31, x, y, f - 1.5f, 0x3A7A68);
                    var petal = f % 2 == 0 ? 0x6FD8FF : 0xB58CFF;
                    foreach (var (dx, dy) in ((int, int)[])[(0, -4), (4, -1), (2, 3), (-2, 3), (-4, -1)])
                        for (var k = 1; k <= 3; k++) Dot(x + dx * k / 3f, y + dy * k / 3f, k == 3 ? 0.8f : 1.3f, k == 3 ? Tone(petal, 1.3f) : petal, true);
                    Dot(x, y, 1.4f, 0xFFF4C0, true);
                }
                Frond(16, 31, 5, 24, 4, 0x2F7A60, 3, 0x4FAE80, false);
                Frond(16, 31, 28, 25, 4, 0x2F7A60, 3, 0x4FAE80, false);
                break;
            case Tile.Anemone:
                for (var i = 0; i < 13; i++)
                {
                    var x = 1.5f + i * 2.4f;
                    var y = 4 + MathF.Abs(i - 6) * 2.2f + Rnd(i) % 4;
                    Stem(16, 26, x, y, (i - 6) * -0.5f, i % 2 == 0 ? 0x2FAE9A : 0x58D8B0, 1, true);
                    Dot(x, y, 1.3f, 0xE8FFB0, true);
                }
                Dot(16, 27, 6, 0x4A3C8A);
                Dot(16, 25.5f, 3.5f, 0x8A6CE0, true);
                for (var i = 0; i < 5; i++) Dot(12 + i * 2, 29 + i % 2, 0.7f, 0x8FFFF0, true);
                break;
            case Tile.Clochette:
                for (var s = 0; s < 3; s++)
                {
                    int x = 7 + s * 9, y = 4 + (int)(Rnd(s) % 7);
                    var way = s == 2 ? -1 : 1;
                    Stem(16, 31, x, y, (s - 1) * 4, 0x4A8A70, 2);
                    for (var b = 0; b < 3; b++)
                    {
                        int bx = x + way * (3 + b), by = y + 2 + b * 6;
                        Stem(x, by - 1, bx, by, 0, 0x4A8A70);
                        for (var row = 0; row < 5; row++)
                        {
                            var half = row < 1 ? 1 : row < 4 ? 2 : 3;
                            for (var dx = -half; dx <= half; dx++)
                                Put(bx + dx, by + row, Tone(0xC488FF, dx < 0 ? 1.2f : dx > 1 ? 0.75f : 1), true);
                        }
                        Put(bx, by + 5, 0xFFF0B8, true);
                        Put(bx, by + 6, 0xFFF0B8, true);
                    }
                }
                Frond(16, 31, 3, 23, 5, 0x2F7A60, 3, 0x4FAE80, false);
                break;
            case Tile.GrandeFeuille:
                foreach (var (tx, ty, lean) in ((int, int, int)[])[(4, 11, -5), (28, 9, 5), (15, 3, -2), (6, 23, -6), (27, 22, 6)])
                {
                    Stem(16, 31, tx, ty + 5, lean * 0.4f, 0x2A6A58, 2);
                    for (var y = -6; y <= 6; y++)
                    {
                        var half = (int)MathF.Round(6 * MathF.Sqrt(Math.Max(0, 1 - y * y / 40f)));
                        for (var x = -half; x <= half; x++)
                        {
                            var vein = x == 0 || (Math.Abs(x) + y * 2 + 40) % 5 == 0;
                            var rim = Math.Abs(x) == half;
                            Put(tx + x, ty + y, rim ? 0x58D8C0 : vein ? 0x6FCF9A : Tone(0x1F6E6A, x < 0 ? 1.25f : 0.9f), rim);
                        }
                    }
                    for (var k = 0; k < 3; k++) Put(tx + (int)(Rnd(tx, k) % 7) - 3, ty + (int)(Rnd(ty, k) % 7) - 3, 0xC8FFF0, true);
                }
                break;
            case Tile.Corolle:
                Stem(15, 31, 15, 12, -2, 0x6A4A6A, 3);
                foreach (var (x, y, arch) in ((float, float, float)[])[(0, 17, 7), (31, 16, 7), (2, 5, 6), (30, 4, 6), (12, 0, 1), (21, 1, 1), (5, 27, 9), (27, 27, 9)])
                    Frond(16, 13, x, y, arch, 0xB0285C, 4, 0xFF6A9A, true);
                Dot(16, 13, 4, 0xFFB040, true);
                Dot(15, 12, 2, 0xFFF0B0, true);
                Frond(16, 31, 4, 28, 3, 0x2F6A58, 3, 0x4FAE80, false);
                Frond(16, 31, 28, 28, 3, 0x2F6A58, 3, 0x4FAE80, false);
                break;
            case Tile.Mycene:
                foreach (var (x, y, r) in ((int, int, int)[])[(8, 20, 5), (20, 14, 7), (27, 23, 4), (14, 26, 3)])
                {
                    Stem(x + 1, 31, x, y, (x - 16) * 0.12f, 0xC8C0E8, 2);
                    for (var row = -r; row <= 0; row++)
                    {
                        var half = (int)MathF.Round(MathF.Sqrt(r * r - row * row));
                        for (var dx = -half; dx <= half; dx++)
                            Put(x + dx, y + row, Tone(0x38B8F0, row < -r / 2 && dx < 0 ? 1.35f : dx > half - 2 ? 0.75f : 1), true);
                    }
                    for (var dx = -r; dx <= r; dx++) Put(x + dx, y + 1, dx % 2 == 0 ? 0xA8F8FF : 0x2A6AB0, true);
                    Put(x - r / 2, y - r / 2, 0xFFFFFF, true);
                    Put(x + r / 3, y - r + 2, 0xD8FFFF, true);
                }
                break;
            case Tile.HerbeHaute:
                for (var b = 0; b < 17; b++)
                {
                    var x = 3 + (int)(Rnd(b) % 26);
                    var top = 8 + (int)(Rnd(b, 1) % 18);
                    var way = (int)(Rnd(b, 2) % 13) - 6;
                    Stem(x, 31, x + way, top, -way * 0.4f, (b % 3) switch { 0 => 0x2F8266, 1 => 0x46A878, _ => 0x62C290 });
                    if (b % 5 == 0) Put(x + way, top - 1, 0xD8FFE0, true);
                }
                break;
            case Tile.Racines:
                for (var v = 0; v < 6; v++)
                {
                    var x = 2 + v * 5 + (int)(Rnd(v) % 3);
                    var length = 20 + (int)(Rnd(v, 1) % 13);
                    for (var y = 0; y < Math.Min(32, length); y++)
                    {
                        var px = x + (int)MathF.Round(MathF.Sin((y + v * 5) / 4f) * 1.4f);
                        Put(px, y, v % 2 == 0 ? 0x5A6A48 : 0x6E5A44);
                        if (v % 3 == 0) Put(px + 1, y, 0x3A4430);
                        if (Rnd(v, y) % 4 == 0) { Put(px - 1, y, 0x5E8A58); Put(px - 2, y + 1, 0x78A868); }
                    }
                }
                break;
            case Tile.FeuillageRose:
                Leaves(color, glow, tile, 0x4A1C48, 0xA03C80, 0xD870B0, 9, 0xFFC8F0);
                break;
            case Tile.RocheCeleste:
                // Des dalles fracturées en biais, comme des falaises qui se délitent.
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var slant = (y + x / 3) & 31;
                    var band = slant / 6;
                    var column = (x + (int)(Rnd(band) % 11)) & 31;
                    var width = 7 + (int)(Rnd(band, 1) % 5);
                    var crack = slant % 6 == 0 || column % width == 0;
                    var lit = slant % 6 == 1 || column % width == 1;
                    var tone = 0.9f + Rnd(band * 9 + column / width, 2) % 5 * 0.06f;
                    var moss = Rnd(x / 3, y / 3 + 40) % 13 == 0;
                    Put(x, y, crack ? 0x2C3040 : moss ? (lit ? 0x5C8A68 : 0x44705A)
                        : Tone(0x646A80, (lit ? 1.25f : slant % 6 == 5 ? 0.82f : 1) * tone * (Rnd(x, y + 7) % 9 == 0 ? 0.9f : 1)));
                }
                break;
        }
        return true;
    }
}
