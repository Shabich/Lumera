namespace Lumera.Core;

/// <summary>Les icônes de l'arsenal. Les armes à manche sont en diagonale, la poignée en bas à gauche.</summary>
public static partial class Textures
{
    private static bool DrawArms(Tile tile, Image32 color, Image32 glow)
    {
        if (tile is < Tile.ArcVeilleur or > Tile.Faux) return false;
        var s = new Sketch();
        const int wood = 0x8A5A3C, woodLight = 0xC89058, vine = 0x4E9A48, leather = 0x7A4A2E, stone = 0x9A96AE,
            silver = 0xCFE4F4, bone = 0xF4ECD8, feather = 0xF4F4FF, gold = 0xE8B45A;

        void Line(float x0, float y0, float x1, float y1, float w, int c, bool g = false) => s.Bar(x0, y0, x1, y1, w, c, g);

        // Une flèche, un dard : hampe en diagonale, pointe effilée en haut, empennage en bas.
        void Arrow(int shaft, int head, int fletch, float from, float to)
        {
            Line(from, 32 - from, to, 32 - to, 2, shaft);
            s.Polygon([(to - 3, 32 - to - 4), (to + 5, 32 - to - 5), (to + 4, 32 - to + 3), (to, 32 - to)],
                (x, y) => x + y < 31 ? Tone(head, 1.25f) : Tone(head, 0.85f));
            s.Polygon([(from, 32 - from), (from - 4, 32 - from - 2), (from - 1, 32 - from - 7), (from + 4, 32 - from - 4)], (_, _) => fletch);
            s.Polygon([(from, 32 - from), (from + 2, 32 - from + 4), (from + 7, 32 - from + 1), (from + 4, 32 - from - 4)], (_, _) => Tone(fletch, 0.78f));
        }

        switch (tile)
        {
            case Tile.Fleche: Arrow(woodLight, stone, feather, 7, 24); break;
            case Tile.Dard:
                Arrow(vine, 0x9B6CFF, 0xFF8AC0, 9, 23);
                s.Ball(27, 5, 2, 2, 0xC8A0FF, true);
                break;
            case Tile.ArcVeilleur:
                // Le bois fait le ventre vers le haut à gauche, la corde ferme la diagonale.
                Line(4, 28, 28, 4, 1, bone);
                foreach (var (x0, y0, x1, y1) in ((int, int, int, int)[])[(4, 28, 4, 19), (4, 19, 8, 12), (8, 12, 12, 8), (12, 8, 19, 4), (19, 4, 28, 4)])
                    Line(x0, y0, x1, y1, 3, wood);
                Line(7, 14, 14, 7, 4.2f, leather);
                s.Ball(10.5f, 10.5f, 1.6f, 1.6f, 0x38E8D0, true);
                s.Ball(4, 28, 1.6f, 1.6f, gold); s.Ball(28, 4, 1.6f, 1.6f, gold);
                break;
            case Tile.Harpon:
                Line(3, 29, 23, 9, 2.6f, wood);
                Line(6, 26, 11, 21, 3.8f, vine);
                s.Polygon([(30, 2), (27, 10), (22, 12), (20, 10), (22, 5)], (x, y) => x + y < 32 ? Tone(silver, 1.15f) : Tone(silver, 0.85f));
                Line(21, 10, 18, 5, 1.6f, silver);
                Line(22, 11, 27, 14, 1.6f, Tone(silver, 0.8f));
                Line(4, 30, 2, 24, 1, vine);
                break;
            case Tile.Dague:
                // Une dent courbe sur une poignée de cuir.
                s.Polygon([(28, 4), (26, 14), (19, 20), (13, 19), (12, 17), (19, 9)], (x, y) => x + y < 33 ? bone : Tone(bone, 0.82f));
                Line(10, 16, 17, 23, 2.8f, gold);
                Line(13, 19, 6, 26, 3.4f, leather);
                s.Ball(5, 27, 2.2f, 2.2f, 0x38E8D0, true);
                break;
            case Tile.Masse:
                Line(4, 28, 19, 13, 3.2f, wood);
                Line(6, 26, 10, 22, 4.4f, leather);
                s.Polygon([(14, 8), (21, 1), (31, 11), (24, 18)], (x, y) => x - y > 12 ? Tone(stone, 0.82f) : x + y < 27 ? Tone(stone, 1.25f) : stone);
                Line(17.5f, 4.5f, 27.5f, 14.5f, 2, silver);
                s.Ball(22, 9, 2.4f, 2.4f, 0xFFB040, true);
                break;
            case Tile.Pavois:
                s.Polygon([(5, 3), (27, 3), (27, 18), (16, 30), (5, 18)], (x, y) =>
                    x is 5 or 26 || y == 3 ? stone : x % 6 == 0 ? Tone(wood, 0.9f) : x < 12 ? Tone(woodLight, 1.1f) : woodLight);
                Line(6, 4, 26, 4, 2, silver);
                s.Ball(16, 13, 6, 6, stone);
                s.Ball(16, 13, 3, 3, 0x38E8D0, true);
                break;
            case Tile.Fronde:
                // Deux lanières, et la poche qui tient un galet.
                Line(6, 3, 12, 20, 1.8f, vine);
                Line(27, 8, 20, 22, 1.8f, vine);
                s.Polygon([(9, 18), (23, 19), (21, 28), (12, 28)], (x, y) => y > 25 ? Tone(leather, 0.75f) : leather);
                s.Ball(16, 19, 5, 4.2f, stone);
                s.Ball(6, 3, 2, 2, 0xFF8A50);
                break;
            case Tile.Galet:
                s.Ball(11, 21, 8, 6.5f, stone);
                s.Ball(22, 22, 6.5f, 5.5f, Tone(stone, 0.85f));
                s.Ball(17, 12, 7, 6, Tone(stone, 1.1f));
                break;
            case Tile.Sarbacane:
                Line(3, 29, 28, 4, 4, 0x9AB858);
                foreach (var t in (float[])[8, 15, 22]) Line(t - 2, 30 - t, t + 2, 34 - t, 1.6f, 0x5A7A34);
                Line(3, 29, 6, 26, 5.4f, leather);
                s.Ball(29, 3, 2.2f, 2.2f, 0x4A6428);
                break;
            case Tile.Volant:
                // Trois pales claires autour d'un moyeu.
                s.Polygon([(16, 14), (13, 2), (20, 3), (22, 9)], (x, y) => y < 6 ? 0xC8FFE4 : feather);
                s.Polygon([(18, 17), (30, 18), (26, 25), (20, 24)], (x, y) => x > 26 ? 0xC8FFE4 : feather);
                s.Polygon([(14, 17), (8, 27), (3, 21), (7, 16)], (x, y) => x < 6 ? 0xC8FFE4 : feather);
                s.Ball(16, 16, 5, 5, woodLight);
                s.Ball(16, 16, 2.4f, 2.4f, 0x38E8D0, true);
                break;
            case Tile.BatonEclats:
                Line(3, 29, 20, 12, 2.8f, wood);
                Line(8, 24, 11, 21, 4, gold);
                Line(17, 11, 17, 7, 2, gold); Line(21, 15, 25, 15, 2, gold);
                s.Polygon([(30, 2), (26, 12), (20, 14), (18, 12), (20, 6)], (x, y) => x + y < 31 ? 0xC8F8FF : 0x58C8FF, true);
                s.Dot(14, 6, 0xC8F8FF, true); s.Dot(27, 19, 0xC8F8FF, true); s.Dot(12, 11, 0x58C8FF, true);
                break;
            case Tile.Eclat:
                s.Polygon([(20, 2), (24, 12), (13, 27), (9, 19)], (x, y) => x + y < 30 ? 0xC8F8FF : 0x58C8FF, true);
                s.Polygon([(27, 13), (28, 20), (20, 29), (19, 23)], (x, y) => 0x3A9AE0, true);
                s.Polygon([(9, 6), (11, 13), (5, 19), (4, 12)], (x, y) => 0x8FE0FF, true);
                break;
            case Tile.PotBraise:
                s.Ball(16, 20, 11, 10, 0xB0603A);
                s.Polygon([(10, 9), (22, 9), (21, 13), (11, 13)], (_, _) => 0x8A4428);
                Line(9, 20, 23, 20, 2.4f, 0xFFB040, true);
                s.Ball(16, 20, 3, 3, 0xFFF0C0, true);
                Line(16, 9, 20, 3, 1.4f, vine);
                s.Ball(21, 3, 2, 2, 0xFF8A30, true);
                break;
            case Tile.Fouet:
                Line(4, 28, 11, 21, 4, leather);
                s.Ball(3.5f, 28.5f, 2.2f, 2.2f, gold);
                foreach (var (x0, y0, x1, y1) in ((int, int, int, int)[])[(11, 21, 14, 12), (14, 12, 21, 6), (21, 6, 27, 9), (27, 9, 27, 17), (27, 17, 22, 21), (22, 21, 24, 28)])
                    Line(x0, y0, x1, y1, 2.2f, vine);
                foreach (var (x, y) in ((int, int)[])[(14, 12), (21, 6), (27, 13)]) s.Ball(x + 1.5f, y - 1, 1.6f, 1.6f, 0x8FFFB0, true);
                break;
            case Tile.Faux:
                Line(4, 29, 23, 8, 2.8f, wood);
                Line(9, 24, 12, 27, 2, wood);
                s.Polygon([(24, 4), (27, 9), (22, 11), (14, 10), (3, 16), (9, 7), (17, 3)], (x, y) => y > 8 ? Tone(stone, 0.85f) : Tone(stone, 1.25f));
                Line(5, 14, 16, 6, 1, silver);
                Line(21, 8, 25, 12, 3.6f, gold);
                break;
        }
        s.Print(color, glow);
        return true;
    }
}
