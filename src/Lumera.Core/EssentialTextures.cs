namespace Lumera.Core;

/// <summary>Les textures et icônes des objets indispensables, dessinées par le code.</summary>
public static partial class Textures
{
    private static bool DrawEssential(Tile tile, Image32 color, Image32 glow)
    {
        if (tile < Tile.Seau || tile > Tile.VerreTeintRose) return false;
        uint Rnd(int x, int y, int salt = 0) => Dice(tile, 60 + salt, x, y);

        // ----- Les faces pleines : chaque pixel est peint. -----
        void Paint(Func<int, int, int> at, Func<int, int, bool>? shines = null)
        {
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
            {
                var rgb = at(x, y);
                color.Set(x, y, rgb);
                if (shines?.Invoke(x, y) == true) glow.Set(x, y, rgb);
            }
        }

        const int Wood = 0x8C6444, Light = 0xC79F74, Dark = 0x5C3F2C, Leather = 0x9A6238, Silver = 0x4AA8FF, Metal = 0x6E7488, Gold = 0xFFD658;
        int Grain(int x, int y, int rgb) => Tone(rgb, Rnd(x / 3, y) % 5 == 0 ? 0.88f : Rnd(x, y, 1) % 7 == 0 ? 1.1f : 1);
        int Planks(int x, int y, int rgb) => y % 8 == 7 ? Tone(rgb, 0.62f) : Grain(x, y, rgb);

        if (tile >= Tile.EnduitBlanc)
        {
            var c = (int)(tile - Tile.EnduitBlanc) % Essentials.Colors;
            var rgb = Essentials.ColorValues[c];
            if (tile < Tile.LaineBlanc)
                Paint((x, y) => Tone(rgb, Rnd(x / 2, y / 2) % 9 == 0 ? 0.94f : Rnd(x, y) % 11 == 0 ? 1.05f : y == 0 ? 1.06f : y == 31 ? 0.9f : 1));
            else if (tile < Tile.VerreTeintBlanc)
                Paint((x, y) => Tone(rgb, ((x / 2 + y / 2) % 2 == 0 ? 1.04f : 0.9f) * (Rnd(x, y) % 6 == 0 ? 0.9f : 1)));
            else
            {
                // Du verre : un cadre et des reflets en diagonale, le reste laisse voir.
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var frame = x < 2 || y < 2 || x > 29 || y > 29;
                    var shine = (x + y) % 9 < 2;
                    var tint = (x + y) % 2 == 0;
                    color.Set(x, y, Tone(rgb, frame ? 0.9f : shine ? 1.35f : 1), frame || shine || tint ? 255 : 0);
                }
            }
            return true;
        }

        if (tile >= Tile.Tableau0 && tile <= Tile.Tableau5)
        {
            var picture = tile - Tile.Tableau0;
            static bool Disc(int x, int y, int cx, int cy, int r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
            int Scene(int x, int y) => picture switch
            {
                0 => Disc(x, y, 21, 10, 5) ? 0xFFF4D0 : Disc(x, y, 9, 8, 3) ? 0xC8D8FF : y > 22 + (int)(3 * Math.Sin(x / 5.0)) ? 0x2F5A48 : Tone(0xF0A0A8, 1.3f - y / 40f),
                1 => y is >= 12 and < 16 && Math.Abs(x - 16) < 10 ? 0x6CC55A : y >= 16 && y < 26 && Math.Abs(x - 16) < 10 - (y - 16) ? 0x8C6444 : Disc(x, y, 16, 9, 3) ? 0x3F8A50 : Disc(x, y, 6, 24, 3) ? 0xF4F8FF : Tone(0x6FB8F0, 0.8f + y / 80f),
                2 => (x - 15) * (x - 15) / 90.0 + (y - 14) * (y - 14) / 22.0 <= 1 ? y > 15 ? 0xD8E8F0 : 0x3A5A9A : x > 23 && x < 29 && Math.Abs(y - 13) < x - 22 ? 0x3A5A9A : y > 24 ? Tone(0x2F3F72, 1 + (x + y) % 3 * 0.1f) : Tone(0xE8883A, 1.2f - y / 36f),
                3 => Disc(x, y, 16, 11, 9) || Disc(x, y, 9, 15, 5) || Disc(x, y, 23, 15, 5) ? Rnd(x, y) % 6 == 0 ? 0x8FE0C0 : 0x2F8A68 : Math.Abs(x - 16) < 2 + (y > 24 ? y - 24 : 0) && y > 14 && y < 29 ? 0x7A5238 : y > 27 ? 0x3F6A40 : 0x1E2A55,
                4 => y < 14 ? Math.Abs(x - 10) < y - 3 || Math.Abs(x - 23) < y - 6 ? y < 8 ? 0xF4F8FF : 0x6A7898 : 0xA8D8F0 : y < 17 ? 0x2F5A48 : (y + x / 3) % 5 == 0 ? 0xB8E8F8 : Math.Abs(x - 10) < 28 - y ? 0x56709A : 0x3E8AC8,
                _ => Disc(x, y, 14, 16, 5) ? 0xE8B890 : Disc(x, y, 14, 12, 5) ? 0x4A3428 : y > 20 && y < 27 && x > 8 && x < 27 ? 0x6A4AA8 : y >= 27 ? 0x8C6444 : Disc(x, y, 24, 7, 4) ? 0xFFE9A8 : 0x23284E,
            };
            Paint((x, y) => x < 2 || y < 2 || x > 29 || y > 29 ? Tone(Gold, x < 1 || y < 1 ? 1.15f : 0.75f) : x < 3 || y < 3 || x > 28 || y > 28 ? Dark : Scene(x, y));
            return true;
        }

        switch (tile)
        {
            case Tile.TorcheBois: Paint((x, y) => Grain(y, x, Wood)); return true;
            case Tile.TorcheFlamme: Paint((x, y) => y < 12 ? 0xFFF4C0 : (x + y) % 5 == 0 ? 0xFFF0A8 : 0xFF9A3A, (_, _) => true); return true;
            case Tile.EchafaudageBois: Paint((x, y) => x % 8 == 0 ? Tone(Light, 0.7f) : Grain(x, y, Light)); return true;
            case Tile.TonneauCote: Paint((x, y) => y is 5 or 6 or 25 or 26 ? Metal : x % 6 == 0 ? Tone(Wood, 0.7f) : Grain(y, x, Wood)); return true;
            case Tile.TonneauDessus:
                Paint((x, y) => (x - 16) * (x - 16) + (y - 16) * (y - 16) is > 120 and < 180 ? Metal : Planks(y, x, Light));
                return true;
            case Tile.PanneauBois: Paint((x, y) => x is 0 or 31 || y is 7 or 31 ? Tone(Light, 0.6f) : Planks(x, y + 3, Light)); return true;
            case Tile.CadreBois: Paint((x, y) => Grain(x, y, Dark)); return true;
            case Tile.FeuBois: Paint((x, y) => y % 6 == 0 ? Tone(Dark, 0.7f) : Grain(x, y, Dark)); return true;
            case Tile.FeuBraise: Paint((x, y) => Rnd(x / 3, y / 3) % 3 == 0 ? 0xFF7A2A : 0x4A3A3A, (x, y) => Rnd(x / 3, y / 3) % 3 == 0); return true;
            case Tile.FeuFlamme: Paint((x, y) => Rnd(x / 2, y / 3) % 4 == 0 ? 0xFFF0A8 : y < 16 ? 0xFFC048 : 0xFF7A2A, (_, _) => true); return true;
            case Tile.SentierDessus:
                Paint((x, y) => x < 2 || y < 2 || x > 29 || y > 29 ? Tone(0xA88A58, 0.82f) : Rnd(x / 3, y / 3) % 7 == 0 ? 0x8E744C : Rnd(x, y) % 6 == 0 ? 0xC4A874 : 0xB09464);
                return true;
            case Tile.GateauDessus:
                Paint((x, y) => (x - 16) % 9 == 0 && (y - 16) % 9 == 0 || Rnd(x / 3, y / 3) % 11 == 0 ? 0xC8486A : Rnd(x, y) % 9 == 0 ? 0xFFFFFF : 0xF8EEF4);
                return true;
            case Tile.GateauCote:
                Paint((x, y) => y < 19 + (x / 3 % 2) * 2 ? 0xF8EEF4 : y is 24 or 25 ? 0xC8486A : Rnd(x, y) % 7 == 0 ? 0xC08A50 : 0xDCA868);
                return true;
        }

        var s = new Sketch();

        // Un seau vu de face : la cuve qui s'évase, son anse, et ce qu'il contient.
        void Bucket(int? content, bool shines = false)
        {
            for (var i = 0; i <= 20; i++)
            {
                var a = Math.PI * i / 20;
                s.Ball(16 - 11 * (float)Math.Cos(a), 12 - 9 * (float)Math.Sin(a), 1.3f, 1.3f, Metal);
            }
            s.Polygon([(5, 11), (27, 11), (23, 29), (9, 29)], (x, y) => Tone(Silver, x < 11 ? 1.3f : x > 21 ? 0.7f : y is 16 or 24 ? 0.8f : 1));
            s.Ball(16, 11.5f, 11, 3.6f, 0x2A4E78);
            if (content is { } rgb) s.Ball(16, 11.5f, 9.5f, 2.8f, rgb, shines);
        }

        void Handle() => s.Bar(5, 28, 21, 12, 3.2f, Wood);
        void Shovel(int head)
        {
            Handle();
            s.Ball(4.5f, 28.5f, 2.4f, 2.4f, Dark);
            s.Polygon([(17, 9), (23, 3), (29, 3), (29, 9), (23, 15)], (x, y) => Tone(head, x + y < 31 ? 1.25f : x + y > 36 ? 0.75f : 1));
        }
        void Food(Action draw) => draw();

        // Les armures, dans la matière du rang.
        void Helmet(int m, int trim)
        {
            s.Ball(16, 15, 12, 11, m);
            s.Fill((x, y) => y > 17 && x > 9 && x < 23 && y < 27, (_, _) => 0x1E1A28);
            s.Bar(5, 17, 27, 17, 2.4f, trim);
            s.Bar(16, 4, 16, 16, 2, trim);
        }
        void Chest(int m, int trim)
        {
            s.Polygon([(4, 6), (11, 4), (16, 9), (21, 4), (28, 6), (27, 14), (23, 14), (23, 28), (9, 28), (9, 14), (5, 14)],
                (x, y) => Tone(m, x < 12 ? 1.2f : x > 21 ? 0.75f : 1));
            s.Bar(9, 22, 23, 22, 2.2f, trim);
            s.Ball(16, 15, 2.6f, 2.6f, trim);
        }
        void Legs(int m, int trim)
        {
            s.Polygon([(8, 5), (24, 5), (26, 29), (19, 29), (16, 13), (13, 29), (6, 29)], (x, y) => Tone(m, x < 13 ? 1.2f : x > 20 ? 0.75f : 1));
            s.Bar(8, 7, 24, 7, 3, trim);
            s.Ball(10, 19, 2.2f, 2.2f, trim);
            s.Ball(22, 19, 2.2f, 2.2f, trim);
        }

        switch (tile)
        {
            case Tile.Seau: Bucket(null); break;
            case Tile.SeauEau: Bucket(0x6FD8F8); break;
            case Tile.SeauLave: Bucket(0xFF8A2A, true); break;
            case Tile.Boussole:
                s.Ball(16, 16, 13, 13, Gold);
                s.Ball(16, 16, 10, 10, 0x23284E);
                foreach (var (x, y) in ((int, int)[])[(16, 8), (16, 24), (8, 16), (24, 16)]) s.Dot(x, y, 0xF4F8FF);
                s.Polygon([(22, 9), (18, 18), (14, 14)], (_, _) => 0xFF6A5A, true);
                s.Polygon([(10, 23), (18, 18), (14, 14)], (_, _) => 0xC8D8FF);
                s.Ball(16, 16, 1.6f, 1.6f, Gold);
                break;
            case Tile.Horloge:
                s.Bar(7, 3, 25, 3, 3.4f, Wood);
                s.Bar(7, 29, 25, 29, 3.4f, Wood);
                s.Polygon([(9, 5), (23, 5), (17, 16), (23, 27), (9, 27), (15, 16)], (x, _) => x < 14 ? 0xE4F4FF : 0xB8D8F0);
                s.Polygon([(12, 9), (20, 9), (16, 15)], (_, _) => 0xFFD658, true);
                s.Polygon([(11, 26), (21, 26), (16, 20)], (_, _) => 0xFFD658, true);
                s.Bar(16, 15, 16, 21, 1, 0xFFE9A8, true);
                break;
            case Tile.LongueVue:
                s.Bar(5, 27, 13, 19, 4.5f, Leather);
                s.Bar(12, 20, 21, 11, 6.5f, Gold);
                s.Bar(20, 12, 26, 6, 8.5f, Leather);
                s.Ball(26, 6, 3.4f, 3.4f, 0x8FE8FF, true);
                break;
            case Tile.Cisailles:
                s.Bar(11, 20, 27, 4, 3.2f, Silver);
                s.Bar(12, 11, 28, 24, 3.2f, Tone(Silver, 0.8f));
                s.Ball(16.5f, 15, 2, 2, Gold);
                foreach (var (x, y) in ((float, float)[])[(8, 25), (8, 8)])
                {
                    s.Ball(x, y, 5.5f, 5.5f, Leather);
                    s.Ball(x, y, 2.4f, 2.4f, 0x23202C);
                }
                break;
            case Tile.CanneAPeche:
                s.Bar(3, 29, 26, 4, 2.4f, Wood);
                s.Ball(8, 23, 3, 3, Metal);
                s.Bar(26, 4, 28, 20, 0.9f, 0xE4F4FF);
                s.Ball(28, 22, 2.6f, 2.6f, 0xE8584A);
                s.Ball(28, 20, 2, 1.6f, 0xF4F8FF);
                break;
            case Tile.PelleBois: Shovel(Light); break;
            case Tile.PellePierre: Shovel(0x9A9CA8); break;
            case Tile.PelleLunargent: Shovel(Silver); break;
            case Tile.Rosee:
                foreach (var (x, y, r) in ((float, float, float)[])[(11, 19, 7), (22, 22, 5), (21, 9, 4)])
                {
                    s.Ball(x, y, r, r, 0x7AE0B0, true);
                    s.Polygon([(x - r * 0.8f, y - r * 0.5f), (x, y - r * 2), (x + r * 0.8f, y - r * 0.5f)], (_, _) => 0x8FF0C0, true);
                    s.Dot((int)x - 2, (int)y - 2, 0xFFFFFF, true);
                }
                break;
            case Tile.Briquet:
                s.Polygon([(4, 20), (12, 13), (20, 20), (13, 28)], (x, y) => Tone(0x6E7080, x + y < 32 ? 1.25f : 0.85f));
                s.Bar(14, 5, 25, 9, 3.6f, Silver);
                s.Bar(25, 9, 24, 19, 3.6f, Silver);
                foreach (var (x, y) in ((int, int)[])[(14, 11), (17, 9), (19, 14), (12, 8), (21, 17)]) s.Dot(x, y, 0xFFB040, true);
                break;
            case Tile.Pain:
                Food(() =>
                {
                    s.Ball(16, 19, 13, 8, 0xD89A50);
                    for (var i = 0; i < 3; i++) s.Bar(9 + i * 6, 14, 12 + i * 6, 20, 1.8f, 0xF4D498);
                });
                break;
            case Tile.Confiture:
                s.Ball(16, 20, 10, 9, 0xC8E4F0);
                s.Ball(16, 21, 8, 7, 0xC8385A);
                s.Bar(9, 9, 23, 9, 5, 0xE8D8B0);
                for (var x = 10; x < 23; x += 3) s.Dot(x, 9, 0xC8486A);
                s.Dot(11, 18, 0xFFFFFF);
                break;
            case Tile.Brochette:
                s.Bar(3, 29, 29, 3, 2, Light);
                s.Ball(10, 22, 5, 5, 0x9A4A2A);
                s.Ball(17, 15, 4.5f, 4.5f, 0xE8486A, true);
                s.Ball(23, 9, 5, 5, 0xA85A32);
                break;
            case Tile.Soupe:
                s.Ball(16, 20, 13, 9, Wood);
                s.Ball(16, 16, 11.5f, 4.5f, 0x4AB0A0);
                s.Ball(12, 15, 3, 2, 0xF0A060);
                s.Ball(20, 17, 2.6f, 1.8f, 0x9AE8F8, true);
                foreach (var (x, y) in ((int, int)[])[(12, 7), (13, 5), (19, 8), (20, 6)]) s.Dot(x, y, 0xE4F4FF);
                break;
            case Tile.CasqueCuir: Helmet(Leather, 0x6A422C); break;
            case Tile.PlastronCuir: Chest(Leather, 0x6A422C); break;
            case Tile.JambieresCuir: Legs(Leather, 0x6A422C); break;
            case Tile.CasqueLunargent: Helmet(Silver, 0xE4F4FF); break;
            case Tile.PlastronLunargent: Chest(Silver, 0xE4F4FF); break;
            case Tile.JambieresLunargent: Legs(Silver, 0xE4F4FF); break;
            case Tile.CasqueEcaille: Helmet(0xB8304A, Gold); break;
            case Tile.PlastronEcaille: Chest(0xB8304A, Gold); break;
            case Tile.JambieresEcaille: Legs(0xB8304A, Gold); break;
            case >= Tile.PigmentBlanc and <= Tile.PigmentRose:
                var rgb = Essentials.ColorValues[tile - Tile.PigmentBlanc];
                s.Ball(16, 25, 12, 4, 0x8C8E9C);
                s.Polygon([(6, 25), (13, 12), (17, 9), (21, 13), (26, 25)], (x, y) => Tone(rgb, Rnd(x / 2, y / 2) % 4 == 0 ? 0.82f : x < 14 ? 1.15f : 1));
                foreach (var (x, y) in ((int, int)[])[(8, 17), (24, 16), (20, 7)]) s.Dot(x, y, rgb);
                break;
            case Tile.TorcheIcone:
                s.Bar(9, 28, 19, 14, 3.6f, Wood);
                s.Ball(21, 11, 5.5f, 6, 0xFF9A3A, true);
                s.Ball(21, 12, 2.8f, 3.2f, 0xFFF4C0, true);
                s.Dot(24, 3, 0xFFC048, true);
                break;
            case Tile.PousseArbre:
            case Tile.PousseArgent:
            case Tile.PousseSombre:
                var (stem, leaf) = tile switch { Tile.PousseArgent => (0xD8DCE8, 0x9AE08A), Tile.PousseSombre => (0x4A3428, 0x2F7A50), _ => (Wood, 0x5CB858) };
                s.Bar(16, 31, 16, 14, 2.6f, stem);
                if (tile == Tile.PousseSombre)
                    for (var i = 0; i < 4; i++) s.Polygon([(16, 5 + i * 4), (8 + (3 - i) * 0.5f, 13 + i * 4), (24 - (3 - i) * 0.5f, 13 + i * 4)], (x, _) => Tone(leaf, x < 16 ? 1.15f : 0.85f));
                else
                {
                    s.Ball(10, 17, 6, 4, leaf);
                    s.Ball(22, 15, 6, 4, Tone(leaf, 0.85f));
                    s.Ball(16, 9, 5.5f, 5.5f, Tone(leaf, 1.12f));
                    s.Dot(14, 7, 0xE8FFD0, true);
                }
                break;
        }
        s.Print(color, glow);
        return true;
    }
}
