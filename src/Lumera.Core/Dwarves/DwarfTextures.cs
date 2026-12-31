namespace Lumera.Core;

/// <summary>Les textures des Forgefonds, dessinées par le code.</summary>
public static partial class Textures
{
    private static bool DrawDwarf(Tile tile, Image32 color, Image32 glow)
    {
        if (tile is < Tile.PierreForgee or > Tile.IconeBiereNoire) return false;

        uint Rnd(int x, int y, int salt = 0) => Noise.Hash(1300 + salt * 61 + (int)tile, x, y, 0);
        static float Grain(uint r) => 0.94f + r % 13 / 100f;
        void Each(Func<int, int, int> paint)
        {
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++) color.Set(x, y, paint(x, y));
        }
        void Lit(int x, int y, int rgb)
        {
            color.Set(x, y, rgb);
            glow.Set(x, y, rgb);
        }
        // Un assemblage de grands blocs : joints sombres, arête haute éclairée, arête basse dans l'ombre.
        int Ashlar(int x, int y, int rgb, int height, int width, int joint)
        {
            var row = y / height;
            var u = (x + row * width / 2) % width;
            var v = y % height;
            if (u == 0 || v == 0) return joint;
            var shade = v == 1 || u == 1 ? 1.2f : v == height - 1 || u == width - 1 ? 0.78f : 1;
            return Tone(rgb, shade * Grain(Rnd(x, y)) * (0.93f + Rnd((x + row * width / 2) / width, row, 2) % 14 / 100f));
        }
        void Rivet(int cx, int cy, int rgb)
        {
            for (var y = -1; y <= 1; y++)
            for (var x = -1; x <= 1; x++)
                color.Set(cx + x, cy + y, Tone(rgb, x + y < 0 ? 1.45f : x + y > 0 ? 0.65f : 1.2f));
        }
        void Ore(int main, int shine, bool glows)
        {
            Each((x, y) => Tone(0x55504E, Grain(Rnd(x / 2, y / 2)) * (Rnd(x / 5, y / 4, 1) % 4 == 0 ? 0.82f : 1)));
            for (var i = 0; i < 9; i++)
            {
                int cx = 3 + (int)(Rnd(i, 0, 3) % 26), cy = 3 + (int)(Rnd(i, 1, 3) % 26), r = 2 + (int)(Rnd(i, 2, 3) % 2);
                for (var y = -r; y <= r; y++)
                for (var x = -r; x <= r; x++)
                {
                    if (Math.Abs(x) + Math.Abs(y) > r) continue;
                    color.Set(cx + x, cy + y, Tone(main, x + y < 0 ? 1.15f : 0.78f));
                }
                if (glows) Lit(cx - 1, cy - 1, shine); else color.Set(cx - 1, cy - 1, shine);
            }
        }

        // Les icônes : des aplats, sur fond vide (-1 efface).
        void Fill(int x0, int y0, int x1, int y1, Func<int, int, int> paint)
        {
            for (var y = Math.Max(0, y0); y < Math.Min(32, y1); y++)
            for (var x = Math.Max(0, x0); x < Math.Min(32, x1); x++)
                if (paint(x, y) is var c && c >= 0) color.Set(x, y, c);
                else color.Rgba[(y * 32 + x) * 4 + 3] = 0;
        }
        void Disc(int cx, int cy, int r, int rgb) =>
            Fill(cx - r, cy - r, cx + r + 1, cy + r + 1, (x, y) =>
                (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r ? Tone(rgb, x + y < cx + cy ? 1.2f : 0.85f)
                : color.Rgba[(y * 32 + x) * 4 + 3] == 0 ? -1 : (color.Rgba[(y * 32 + x) * 4] << 16) | (color.Rgba[(y * 32 + x) * 4 + 1] << 8) | color.Rgba[(y * 32 + x) * 4 + 2]);

        const int Stone = 0x5D5754, Joint = 0x2C2827, Copper = 0xC8703C, Verdigris = 0x4E9A86, Gold = 0xF0B840, Iron = 0x3E3C44, Oak = 0x6A4526, Ember = 0xFF7A22;
        switch (tile)
        {
            case Tile.PierreForgee:
                Each((x, y) => Ashlar(x, y, Stone, 16, 32, Joint));
                break;
            case Tile.PierreRunique:
            {
                Each((x, y) => x < 3 || y < 3 || x > 28 || y > 28 ? Ashlar(x, y, Stone, 32, 32, Joint) : x is 3 or 28 || y is 3 or 28 ? Joint : Tone(0x47413F, Grain(Rnd(x, y))));
                // Une rune taillée : un fût et trois traits en biais, tous d'or.
                for (var y = 8; y <= 23; y++) { Lit(15, y, 0xFFC45A); Lit(16, y, 0xE89A30); }
                for (var i = 0; i <= 6; i++)
                {
                    Lit(16 + i, 9 + i, 0xFFC45A);
                    Lit(15 - i, 13 + i, 0xFFC45A);
                    Lit(16 + i, 19 - i / 2, 0xE89A30);
                }
                foreach (var (x, y) in ((int, int)[])[(7, 7), (24, 7), (7, 24), (24, 24)]) Lit(x, y, 0xFFD880);
                break;
            }
            case Tile.DallageMartele:
                Each((x, y) =>
                {
                    int u = (x + y) % 16, v = (x - y + 32) % 16;
                    if (u == 0 || v == 0) return Joint;
                    var alt = ((x + y) / 16 + (x - y + 32) / 16) % 2 == 0;
                    return Tone(alt ? 0x6C635C : 0x514A47, (u == 1 || v == 1 ? 1.14f : 1) * Grain(Rnd(x, y)));
                });
                break;
            case Tile.BriqueSuie:
                Each((x, y) => Ashlar(x, y, Rnd(x / 8, y / 8, 4) % 5 == 0 ? 0x4A2E28 : 0x3A2C2A, 8, 16, 0x191415));
                break;
            case Tile.CuivreMartele:
                Each((x, y) =>
                {
                    int cx = x / 6 * 6 + 3, cy = y / 6 * 6 + 3, d = (x - cx) + (y - cy);
                    return x % 16 == 0 || y % 16 == 0 ? Tone(Copper, 0.55f) : Tone(Copper, (d < -2 ? 1.25f : d > 2 ? 0.8f : 1) * Grain(Rnd(x / 3, y / 3)));
                });
                foreach (var (x, y) in ((int, int)[])[(3, 3), (13, 3), (19, 3), (29, 3), (3, 29), (13, 29), (19, 29), (29, 29)]) Rivet(x, y, Copper);
                break;
            case Tile.CuivreOxyde:
                Each((x, y) => x % 16 == 0 || y % 16 == 0 ? Tone(Verdigris, 0.5f)
                    : Noise.Value2(77, x, y, 7) > 40000 ? Tone(0x9A6A48, Grain(Rnd(x, y))) : Tone(Verdigris, (Noise.Value2(78, x, y, 5) / 65536f * 0.45f + 0.8f) * Grain(Rnd(x, y))));
                foreach (var (x, y) in ((int, int)[])[(3, 3), (29, 3), (3, 29), (29, 29), (13, 19), (19, 13)]) Rivet(x, y, Verdigris);
                break;
            case Tile.Dorure:
                Each((x, y) => x < 2 || y < 2 ? Tone(Gold, 1.25f) : x > 29 || y > 29 ? Tone(Gold, 0.62f)
                    : Tone(Gold, ((x + y) / 5 % 3 == 0 ? 1.15f : (x - y + 64) / 7 % 3 == 0 ? 0.86f : 1) * Grain(Rnd(x, y))));
                for (var i = 0; i < 9; i++) Lit(4 + (int)(Rnd(i, 0, 5) % 24), 4 + (int)(Rnd(i, 1, 5) % 24), 0xFFF2B0);
                break;
            case Tile.FerForge:
                Each((x, y) => y % 16 == 0 ? 0x17161C : Tone(Iron, (y % 16 == 1 ? 1.35f : y % 16 == 15 ? 0.7f : 1) * Grain(Rnd(x / 4, y))));
                for (var x = 4; x < 32; x += 8) { Rivet(x, 4, 0x6E6C7A); Rivet(x, 20, 0x6E6C7A); }
                break;
            case Tile.GrilleFer:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var frame = x < 3 || y < 3 || x > 28 || y > 28;
                    var bar = x % 8 is 3 or 4 || y is 15 or 16;
                    color.Set(x, y, Tone(Iron, x % 8 == 3 ? 1.4f : frame && (x == 0 || y == 0) ? 1.5f : 1), frame || bar ? 255 : 0);
                }
                break;
            case Tile.Braises:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var n = Noise.Value2(91, x, y, 6);
                    if (n > 39000) Lit(x, y, n > 47000 ? 0xFFD060 : Tone(Ember, Grain(Rnd(x, y))));
                    else color.Set(x, y, Tone(0x2A2020, Grain(Rnd(x / 2, y / 2)) * (n > 33000 ? 1.7f : 1)));
                }
                break;
            case Tile.CristalLampe:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var frame = x < 3 || y < 3 || x > 28 || y > 28;
                    if (frame) { color.Set(x, y, Tone(Copper, x < 1 || y < 1 ? 1.3f : x > 30 || y > 30 ? 0.6f : 0.95f)); continue; }
                    var facet = (Math.Abs(x - 16) + Math.Abs(y - 16)) / 5;
                    var side = (x > 16 ? 1 : 0) + (y > 16 ? 2 : 0);
                    Lit(x, y, facet == 0 ? 0xFFFBE0 : Tone(0xFFC860, 1.15f - facet * 0.1f - side * 0.06f));
                }
                foreach (var (x, y) in ((int, int)[])[(1, 1), (30, 1), (1, 30), (30, 30)]) color.Set(x, y, 0xFFE0A0);
                break;
            case Tile.Houille:
                Ore(0x17151A, 0x8A8696, false);
                break;
            case Tile.FilonCuivre:
                Ore(Copper, 0x8FE0B8, false);
                break;
            case Tile.FilonOr:
                Ore(Gold, 0xFFF4B0, true);
                break;
            case Tile.Cadran:
            {
                Each((x, y) =>
                {
                    double dx = x - 15.5, dy = y - 15.5, d = Math.Sqrt(dx * dx + dy * dy);
                    return d > 15.5 ? Tone(Iron, Grain(Rnd(x, y))) : d > 12.5 ? Tone(Copper, dx + dy < 0 ? 1.25f : 0.75f) : Tone(0xF4E4C0, Grain(Rnd(x, y)));
                });
                for (var i = 0; i < 12; i++)
                {
                    var a = i * Math.PI / 6;
                    int x = (int)Math.Round(15.5 + Math.Sin(a) * 10.5), y = (int)Math.Round(15.5 - Math.Cos(a) * 10.5);
                    color.Set(x, y, Joint);
                    if (i % 3 == 0) color.Set(x, y + 1, Joint);
                }
                for (var i = 0; i <= 8; i++) { color.Set(15, 16 - i, Joint); color.Set(16, 16 - i, Joint); }
                for (var i = 0; i <= 6; i++) { color.Set(16 + i, 16 + i / 2, 0x8A3020); color.Set(16 + i, 17 + i / 2, 0x8A3020); }
                Rivet(15, 16, Gold);
                for (var y = 4; y < 28; y++)
                for (var x = 4; x < 28; x++)
                    if ((x - 15.5) * (x - 15.5) + (y - 15.5) * (y - 15.5) < 100 && (color.Rgba[(y * 32 + x) * 4] > 200))
                        glow.Set(x, y, 0x605030);
                break;
            }
            case Tile.BoisEtai:
                Each((x, y) => x % 11 == 0 ? Tone(Oak, 0.55f) : Tone(Oak, (Rnd(x, y / 5) % 4 == 0 ? 0.82f : Rnd(x, y / 3, 1) % 6 == 0 ? 1.16f : 1) * Grain(Rnd(x, y))));
                foreach (var y in (int[])[6, 25])
                    foreach (var x in (int[])[5, 16, 27]) Rivet(x, y, 0x55525C);
                break;
            case Tile.VerreAmbre:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                    Lit(x, y, x % 10 == 0 ? Tone(Copper, 0.8f) : Tone(0xFFB44A, 1.2f - Math.Abs(y - 18) / 40f - Math.Abs(x % 10 - 5) / 30f));
                break;
            case Tile.IconeChariot:
                Fill(4, 9, 27, 21, (x, y) => x % 7 == 4 || y is 9 or 10 ? Iron : Tone(Oak, (y % 4 == 0 ? 0.7f : 1) * Grain(Rnd(x, y))));
                foreach (var (x, y, c) in ((int, int, int)[])[(8, 7, 0x2A2830), (14, 5, Copper), (19, 7, 0x6A645E), (23, 6, Gold)])
                    Disc(x, y, 3, c);
                Disc(10, 25, 4, Iron);
                Disc(22, 25, 4, Iron);
                Disc(10, 25, 1, Copper);
                Disc(22, 25, 1, Copper);
                break;
            case Tile.IconePiocheRunique:
            {
                // La pioche de lunargent, au fer doré et aux runes qui luisent.
                var pick = Draw(Tile.PiocheLunargent).Color.Rgba;
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var i = (y * 32 + x) * 4;
                    if (pick[i + 3] == 0) continue;
                    var metal = pick[i + 2] > pick[i] + 12;
                    var light = (pick[i] + pick[i + 1] + pick[i + 2]) / 3f / 170f;
                    var rgb = metal ? Tone(Gold, light) : (pick[i] << 16) | (pick[i + 1] << 8) | pick[i + 2];
                    if (metal && (x + y * 3) % 11 == 0) Lit(x, y, 0xFFF0B0);
                    else color.Set(x, y, rgb);
                }
                break;
            }
            case Tile.IconeCasqueLanterne:
                Disc(16, 18, 11, Copper);
                Fill(3, 19, 29, 32, (_, _) => -1);
                Fill(4, 19, 28, 23, (x, _) => x % 6 == 0 ? Gold : Iron);
                Fill(12, 9, 20, 18, (_, _) => Gold);
                for (var y = 11; y < 16; y++)
                for (var x = 14; x < 18; x++) Lit(x, y, 0xFFE8A0);
                break;
            case Tile.IconeBiereNoire:
                Fill(8, 11, 22, 28, (x, y) => y is 14 or 15 or 24 or 25 ? Copper : Tone(Oak, x % 4 == 0 ? 0.7f : 1));
                Fill(22, 14, 27, 17, (_, _) => Copper);
                Fill(25, 17, 27, 22, (_, _) => Copper);
                Fill(22, 22, 27, 25, (_, _) => Copper);
                foreach (var (x, r) in ((int, int)[])[(10, 3), (15, 4), (20, 3)]) Disc(x, 10, r, 0xF4ECD8);
                break;
            default: // TasMinerai
                Each((x, y) =>
                {
                    int cx = x / 7, cy = y / 7;
                    var kind = Rnd(cx, cy, 6) % 4;
                    var rgb = kind == 0 ? Gold : kind == 1 ? Copper : kind == 2 ? 0x1E1C22 : 0x66605C;
                    return x % 7 == 0 || y % 7 == 0 ? Joint : Tone(rgb, (x % 7 + y % 7 < 6 ? 1.2f : 0.82f) * Grain(Rnd(x, y)));
                });
                for (var i = 0; i < 6; i++) Lit(2 + (int)(Rnd(i, 0, 7) % 28), 2 + (int)(Rnd(i, 1, 7) % 28), 0xFFE890);
                break;
        }
        return true;
    }
}
