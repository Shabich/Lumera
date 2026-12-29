namespace Lumera.Core;

/// <summary>Les plantes de décor et la roche des îles.</summary>
public static partial class Textures
{
    private static bool DrawFlora(Tile tile, Image32 color, Image32 glow)
    {
        // Les objets et les bois des forêts sont dessinés ailleurs.
        if (tile is < Tile.Fougere or Tile.Grappin or Tile.BottesPlume or Tile.Flute or >= Tile.TroncArgentCote and <= Tile.FeuillageDore) return false;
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
            case Tile.PlanteMachoire:
                // Trois tiges épaisses, chacune finie par une gueule ouverte bordée de dents.
                Frond(16, 31, 2, 24, 6, 0x2F7A4A, 4, 0x58A468, false);
                Frond(16, 31, 30, 24, 6, 0x2F7A4A, 4, 0x58A468, false);
                foreach (var (x, y, bend, r) in ((int, int, int, float)[])[(16, 9, 0, 6.5f), (7, 18, -3, 4.5f), (25, 17, 3, 4.5f)])
                {
                    Stem(16, 31, x, y + r, bend, 0x3A8C50, 2);
                    Dot(x, y, r, 0x9A2A5C);
                    // La gueule : une fente sombre, des dents claires en haut et en bas.
                    for (var dx = -(int)r; dx <= (int)r; dx++)
                    {
                        var half = (int)MathF.Round((r - MathF.Abs(dx)) * 0.45f);
                        for (var dy = -half; dy <= half; dy++) Put(x + dx, y + dy, 0x2A0C20);
                        if (dx % 2 == 0 && half > 0) { Put(x + dx, y - half, 0xF5ECD9, true); Put(x + dx, y + half, 0xF5ECD9, true); }
                    }
                    Dot(x - r / 2, y - r * 0.65f, 0.9f, 0xFF8AB8, true);
                    Dot(x + r / 2, y - r * 0.65f, 0.9f, 0xFF8AB8, true);
                }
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
            case Tile.Algue:
                // Un ruban qui se raccorde de bas en haut, avec ses lames et ses flotteurs.
                for (var y = 0; y < 32; y++)
                {
                    var x = 15 + (int)MathF.Round(MathF.Sin(y * MathF.Tau / 32) * 4);
                    for (var w = -2; w <= 2; w++) Put(x + w, y, Tone(0x2E8A5C, w < 0 ? 1.25f : w == 2 ? 0.75f : 1));
                    Put(x, y, 0x8FD878);
                }
                foreach (var (y, side) in ((int, int)[])[(4, 1), (12, -1), (20, 1), (28, -1)])
                {
                    var x = 15 + (int)MathF.Round(MathF.Sin(y * MathF.Tau / 32) * 4);
                    for (var k = 3; k <= 11; k++)
                        for (var t = -1; t <= (k < 8 ? 1 : 0); t++) Put(x + side * k, y - k / 3 + t, Tone(0x46A868, t < 0 ? 1.2f : 0.85f));
                    Dot(x + side * 4, y + 2, 1.6f, 0xD8F07A, true);
                }
                break;
            case Tile.HerbeMarine:
                for (var b = 0; b < 12; b++)
                {
                    var x = 3 + (int)(Rnd(b) % 26);
                    var top = 12 + (int)(Rnd(b, 1) % 14);
                    var way = (int)(Rnd(b, 2) % 11) - 5;
                    Stem(x, 31, x + way, top, way * 0.8f, (b % 3) switch { 0 => 0x1F7A6A, 1 => 0x35A488, _ => 0x58C8A0 }, 2);
                }
                break;
            case Tile.CorailRose:
                // Un éventail : des branches qui se divisent, au bout clair.
                for (var i = 0; i < 9; i++)
                {
                    float x = 2 + i * 3.5f, y = 5 + MathF.Abs(i - 4) * 2.6f + Rnd(i) % 3;
                    Stem(16, 31, x, y, (i - 4) * -0.6f, 0xE0588A, 2);
                    Stem((16 + x) / 2, (31 + y) / 2 - 2, x + (i < 4 ? -3 : 3), y + 4, 0, 0xF07898);
                    Dot(x, y, 1.6f, 0xFFC0D0, true);
                }
                Dot(16, 30, 3.5f, 0x9A3A62);
                break;
            case Tile.CorailBleu:
                foreach (var (x, y) in ((int, int)[])[(5, 14), (11, 6), (17, 3), (23, 9), (28, 17), (14, 16), (20, 18)])
                {
                    Stem(16, 31, x, y, (x - 16) * -0.2f, 0x3A70C8, 3);
                    Dot(x + 1, y, 2.2f, 0x6FE8FF, true);
                    Put(x + 1, y - 1, 0xE8FFFF, true);
                }
                Dot(16, 30, 5, 0x2A3C80);
                break;
            case Tile.CorailBraise:
                foreach (var (x, y, r) in ((int, int, int)[])[(9, 23, 7), (22, 20, 8), (16, 12, 6), (26, 28, 4), (5, 29, 3)])
                {
                    Dot(x, y, r, 0xE07030);
                    // Les sillons d'un corail-cerveau.
                    for (var dy = -r + 2; dy < r - 1; dy += 3)
                    for (var dx = -r + 2; dx < r - 1; dx++)
                        Put(x + dx, y + dy + (int)MathF.Round(MathF.Sin(dx * 1.3f)), 0xFFC860, dx % 3 == 0);
                }
                break;
            case Tile.EtoileDeMer:
                for (var arm = 0; arm < 5; arm++)
                {
                    var angle = arm * MathF.Tau / 5 - MathF.PI / 2;
                    for (var k = 0; k <= 13; k++)
                    {
                        float x = 16 + MathF.Cos(angle) * k, y = 16 + MathF.Sin(angle) * k;
                        Dot(x, y, 3.6f - k * 0.2f, 0xF08048);
                        if (k % 3 == 1) Put((int)x, (int)y, 0xFFE0A0, true);
                    }
                }
                Dot(16, 16, 3, 0xF8A060);
                break;
            case Tile.Coquillage:
                for (var i = -6; i <= 6; i++)
                {
                    var angle = i * 0.2f - MathF.PI / 2;
                    for (var k = 0; k <= 22; k++)
                        Dot(16 + MathF.Cos(angle) * k, 27 + MathF.Sin(angle) * k, 1.3f, i % 2 == 0 ? (k > 18 ? 0xFFF0F8 : 0xF0C0D8) : 0xC89CE0);
                }
                Dot(16, 24, 3.2f, 0xF8FCFF, true);
                Put(15, 23, 0xFFFFFF, true);
                break;
            case Tile.Recif:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var lump = Rnd((x + (y / 5) * 3) / 6, y / 5) % 4;
                    var body = lump switch { 0 => 0x8A5A9A, 1 => 0xB06080, 2 => 0x6A6AA8, _ => 0xC07A68 };
                    Put(x, y, Tone(body, Rnd(x, y + 3) % 7 == 0 ? 1.25f : Rnd(x + 5, y) % 6 == 0 ? 0.75f : 1));
                }
                for (var i = 0; i < 14; i++)
                {
                    int x = 2 + (int)(Rnd(i, 7) % 28), y = 2 + (int)(Rnd(i, 8) % 28);
                    Dot(x, y, 1.4f, 0x3A2450);
                    if (i % 3 == 0) Put(x, y, 0x8FFFF0, true);
                }
                break;
            case Tile.PierreSculptee or Tile.PierreMoussue:
                // Deux assises de grandes pierres biseautées.
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var bx = (x + (y < 16 ? 0 : 16)) % 32;
                    int u = bx, v = y % 16;
                    var edge = u == 0 || v == 0;
                    var light = u == 1 || v == 1;
                    var shade = u == 31 || v == 15;
                    var grain = Rnd(x, y) % 9 == 0 ? 0.92f : Rnd(x + 40, y) % 11 == 0 ? 1.08f : 1;
                    Put(x, y, edge ? 0x3C3848 : Tone(0x9A94A8, (light ? 1.2f : shade ? 0.78f : 1) * grain));
                }
                if (tile == Tile.PierreSculptee)
                {
                    // Une spirale gravée au cœur de chaque assise.
                    foreach (var (cx, cy) in ((int, int)[])[(16, 8), (0, 24), (32, 24)])
                        for (var i = 0; i < 90; i++)
                        {
                            var a = i * 0.16f;
                            var r = 0.8f + i * 0.055f;
                            int x = cx + (int)MathF.Round(MathF.Cos(a) * r), y = cy + (int)MathF.Round(MathF.Sin(a) * r);
                            Put(x, y, 0x55506A);
                            Put(x, y + 1, 0xBCB6CC);
                        }
                }
                else
                {
                    for (var i = 0; i < 22; i++)
                    {
                        float x = Rnd(i, 20) % 32, y = i < 12 ? Rnd(i, 21) % 7 : Rnd(i, 21) % 32;
                        Dot(x, y, 1 + Rnd(i, 22) % 3, (i % 3) switch { 0 => 0x3E7A52, 1 => 0x55985E, _ => 0x2F6448 });
                    }
                    for (var i = 0; i < 6; i++) Put((int)(Rnd(i, 23) % 32), (int)(Rnd(i, 24) % 14), 0xC8F0A8);
                }
                break;
            case Tile.Glyphe:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var border = Math.Min(Math.Min(x, 31 - x), Math.Min(y, 31 - y));
                    Put(x, y, border == 0 ? 0x24202E : border == 1 ? 0x8A849A : border == 2 ? 0x3C3848 : Tone(0x57526A, Rnd(x, y) % 7 == 0 ? 1.12f : 1));
                }
                // L'œil des veilleurs : un cercle, sa pupille et quatre rayons.
                for (var i = 0; i < 80; i++)
                {
                    var a = i * MathF.Tau / 80;
                    Put((int)MathF.Round(15.5f + MathF.Cos(a) * 8), (int)MathF.Round(15.5f + MathF.Sin(a) * 6), 0x58F0E0, true);
                }
                Dot(15.5f, 15.5f, 2.8f, 0xD8FFF8, true);
                for (var k = 4; k <= 7; k++)
                    foreach (var (x, y) in ((int, int)[])[(15, 9 - (k - 4)), (16, 22 + (k - 4)), (15 - k - 2, 15), (16 + k + 2, 16)])
                        Put(x, y, 0x9B8CFF, true);
                break;
            case Tile.Calcaire or Tile.Basalte:
                var pale = tile == Tile.Calcaire;
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var grain = (Rnd(x / 2, y / 2) % 7) switch { 0 => 0.88f, 1 => 1.1f, _ => 1 };
                    if (pale)
                    {
                        // Des lits horizontaux fins, un peu ondulés.
                        var bed = (y + (int)(Rnd(x / 8, 3) % 3)) % 8;
                        Put(x, y, Tone(0xC8B89C, grain * (bed == 0 ? 0.8f : bed == 1 ? 1.1f : 1)));
                    }
                    else
                    {
                        // Des prismes verticaux serrés.
                        var col = (x + (int)(Rnd(y / 11, 4) % 5)) % 8;
                        Put(x, y, Tone(0x413C4C, grain * (col == 0 ? 0.65f : col == 1 ? 1.3f : y % 16 == 0 ? 0.75f : 1)));
                    }
                }
                break;
            case Tile.OsFossile:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                    {
                    Put(x, y, Tone(0xE4D8BC, Rnd(x, y) % 13 == 0 ? 0.86f : x == 0 || y == 0 ? 0.75f : y > 27 ? 0.88f : 1));
                    // Une phosphorescence discrète, pour qu'on les devine dans le noir.
                    if (x > 1 && y > 1 && x < 30 && y < 30 && Rnd(x + 50, y) % 5 == 0) Put(x, y, 0x8FB8A8, true);
                }
                for (var i = 0; i < 5; i++)
                {
                    float x = 4 + Rnd(i, 5) % 24, y = 4 + Rnd(i, 6) % 24;
                    for (var k = 0; k < 7; k++) Put((int)x + k, (int)y + (int)(Rnd(i, k) % 2), 0x8F8068);
                }
                break;
            case Tile.RacineAncienne:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var fibre = (x + (int)MathF.Round(MathF.Sin(y * MathF.Tau / 32) * 3) + 32) % 6;
                    Put(x, y, Tone(0x6E4A3C, (fibre == 0 ? 0.6f : fibre == 1 ? 1.25f : 1) * (Rnd(x, y) % 9 == 0 ? 0.85f : 1)));
                }
                for (var i = 0; i < 4; i++) Dot(Rnd(i, 7) % 32, Rnd(i, 8) % 32, 1.2f, 0x5FA878);
                break;
            case Tile.MousseLueur:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                    Put(x, y, Tone(0x1F5C68, (Rnd(x / 2, y / 2) % 5) switch { 0 => 0.75f, 1 => 1.25f, _ => 1 }));
                for (var i = 0; i < 26; i++) Put((int)(Rnd(i, 9) % 32), (int)(Rnd(i, 10) % 32), 0x6FF0D8, true);
                for (var i = 0; i < 5; i++) Dot(Rnd(i, 11) % 32, Rnd(i, 12) % 32, 1.6f, 0x9FFFE8, true);
                break;
            case Tile.ChapeauLueur:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                    Put(x, y, Tone(0x7A58C0, (Rnd(x / 3, y / 3) % 5) switch { 0 => 0.85f, 1 => 1.15f, _ => 1 }), Rnd(x, y) % 3 == 0);
                for (var i = 0; i < 9; i++) Dot(Rnd(i, 13) % 32, Rnd(i, 14) % 32, 1.5f + Rnd(i, 15) % 2, 0xE8D8FF, true);
                break;
            case Tile.HerbeNuage:
                for (var b = 0; b < 12; b++)
                {
                    var x = 4 + (int)(Rnd(b) % 24);
                    var top = 14 + (int)(Rnd(b, 1) % 12);
                    var way = (int)(Rnd(b, 2) % 11) - 5;
                    Stem(x, 31, x + way, top, -way * 0.3f, b % 2 == 0 ? 0x7FB8C8 : 0xA8D8DC);
                    Dot(x + way, top, 1.8f + Rnd(b, 3) % 2, 0xF0F8FF, b % 3 == 0);
                }
                break;
            case Tile.FleurAzur:
                for (var f = 0; f < 3; f++)
                {
                    int x = 7 + f * 9, y = f == 1 ? 8 : 15 + f;
                    Stem(16, 31, x, y + 3, (f - 1) * 2, 0x3E8A72);
                    // Quatre pétales en croix, un cœur clair.
                    foreach (var (dx, dy) in ((int, int)[])[(0, -1), (1, 0), (0, 1), (-1, 0)])
                        for (var k = 1; k <= 4; k++) Dot(x + dx * k, y + dy * k, k is 2 or 3 ? 1.5f : 0.8f, k == 4 ? 0xC8F0FF : 0x4A9AF0, true);
                    Dot(x, y, 1.4f, 0xFFF4B0, true);
                }
                break;
            case Tile.CristalAzur:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    // Des facettes en losanges.
                    int u = (x + y) % 16, v = (x - y + 32) % 16;
                    var edge = u == 0 || v == 0;
                    Put(x, y, edge ? 0xE0F8FF : Tone(((x + y) / 16 + (x - y + 32) / 16) % 2 == 0 ? 0x4AA8F0 : 0x2E78D0, u < 4 ? 1.2f : v > 12 ? 0.8f : 1), edge || Rnd(x, y) % 3 == 0);
                }
                break;
        }
        return true;
    }
}
