namespace Lumera.Core;

/// <summary>Les textures des meubles, des cultures, des plantes et des blocs spéciaux.</summary>
public static partial class Textures
{
    private static void DrawBlock(Tile tile, Image32 color, Image32 glow)
    {
        const int Wood = 0xC79F74, WoodDark = 0x7C5D43, WoodDeep = 0x5C3F33, Iron = 0x6A6C78, IronLight = 0x9A9CA8, Turquoise = 0x38E8D0;
        uint Rnd(int x, int y, int salt = 0) => Dice(tile, 60 + salt, x, y);

        void Put(int x, int y, int rgb, bool shine = false, int alpha = 255)
        {
            color.Set(x, y, rgb, alpha);
            if (shine) glow.Set(x, y, rgb);
        }
        void Each(Func<int, int, int> paint)
        {
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
                Put(x, y, paint(x, y));
        }
        // Le veinage d'une planche : des fibres horizontales et quelques nœuds.
        int Grained(int x, int y, int tone) =>
            Tone(tone, Rnd(x / 5, y) % 7 == 0 ? 0.88f : Rnd(x / 3, y, 1) % 11 == 0 ? 1.08f : Rnd(x / 2, y / 2, 2) % 37 == 0 ? 0.72f : 1f);
        // Un rectangle en relief : clair en haut et à gauche, sombre en bas et à droite.
        void Panel(int x0, int y0, int x1, int y1, Func<int, int, int> paint, bool raised = true)
        {
            for (var y = y0; y < y1; y++)
            for (var x = x0; x < x1; x++)
            {
                var lit = x == x0 || y == y0;
                var dim = x == x1 - 1 || y == y1 - 1;
                var by = lit == dim ? 1f : lit == raised ? 1.2f : 0.7f;
                Put(x, y, Tone(paint(x, y), by));
            }
        }
        void Nail(int x, int y)
        {
            Put(x, y, 0xD8DAE4); Put(x + 1, y, IronLight); Put(x, y + 1, IronLight); Put(x + 1, y + 1, 0x3A3C46);
        }
        // Une boule éclairée, pour les fruits, les lanternes et les bulbes.
        void Orb(int cx, int cy, float r, int rgb, bool shine)
        {
            for (var y = (int)(cy - r) - 1; y <= cy + r + 1; y++)
            for (var x = (int)(cx - r) - 1; x <= cx + r + 1; x++)
            {
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                var light = -(x - cx + y - cy) / r;
                Put(x, y, Tone(rgb, light > 0.7f ? 1.3f : light > 0.1f ? 1.1f : light > -0.6f ? 0.95f : 0.74f), shine);
            }
        }
        // Une petite feuille avec sa nervure.
        void Leaf(int x, int y, int dx, int length, int rgb)
        {
            for (var k = 0; k < length; k++)
            {
                var half = k < length / 2 ? k / 2 + 1 : (length - k) / 2;
                for (var w = -half; w <= half; w++) Put(x + dx * k, y - k / 3 + w, Tone(rgb, w == 0 ? 1.25f : w < 0 ? 1.08f : 0.82f));
            }
        }
        // Une touffe de brins qui s'élancent et retombent, et des épis quand le blé mûrit.
        void Crop(int height, int stem, int ear, int stems, bool heads, bool shine)
        {
            // Les longues feuilles d'abord, en oblique : la pointe plie vers le bas.
            for (var b = 0; b < stems * 2; b++)
            {
                var r = Rnd(b, 1);
                int x = 3 + b * 25 / (stems * 2) + (int)(r % 3), length = height / 2 + (int)((r >> 4) % Math.Max(1, height / 3)), way = b % 2 == 0 ? -1 : 1;
                for (var k = 0; k < length; k++)
                {
                    var droop = k > length * 2 / 3 ? (k - length * 2 / 3) * 2 / 3 : 0;
                    Put(x + way * (k * k / (length + 4)), 31 - k + droop, Tone(stem, k < length / 3 ? 0.66f : k > length * 2 / 3 ? 1.15f : 0.88f));
                }
            }
            if (!heads) return;
            for (var b = 0; b < stems; b++)
            {
                var r = Rnd(b, 0);
                int x = 3 + b * 26 / stems + (int)(r % 3), top = 31 - height + (int)((r >> 4) % 5), lean = (int)((r >> 8) % 5) - 2;
                for (var y = 31; y > top + 7; y--) Put(x + lean * (31 - y) * (31 - y) / (height * height), y, Tone(stem, 1.08f));
                for (var k = 0; k < 4; k++)
                {
                    var y = top + k * 2;
                    Put(x + lean - 1, y + 1, Tone(ear, 1.15f), shine); Put(x + lean + 1, y, Tone(ear, 0.82f), shine);
                    Put(x + lean, y, ear, shine); Put(x + lean, y + 1, Tone(ear, 0.9f), shine);
                }
                Put(x + lean, top - 1, 0xFFF8D0, shine); Put(x + lean, top - 2, Tone(ear, 1.2f), shine);
            }
        }

        switch (tile)
        {
            case Tile.EtabliDessus:
                Each((x, y) => Grained(x, y, WoodDark));
                Panel(3, 3, 29, 29, (x, y) => Grained(x, y, Wood));
                // Une grille de tracé, une scie et un marteau posés là.
                for (var i = 5; i < 27; i++)
                {
                    Put(i, 11, Tone(Wood, 0.72f)); Put(i, 20, Tone(Wood, 0.72f));
                    Put(11, i, Tone(Wood, 0.72f)); Put(20, i, Tone(Wood, 0.72f));
                }
                Panel(5, 5, 9, 17, (_, _) => IronLight);
                for (var y = 6; y < 16; y += 2) Put(9, y, IronLight);
                Panel(5, 17, 9, 22, (_, _) => 0x8A5A3C);
                Panel(21, 6, 27, 10, (_, _) => Iron);
                Panel(23, 10, 25, 20, (_, _) => 0x8A5A3C);
                foreach (var (x, y) in ((int, int)[])[(1, 1), (29, 1), (1, 29), (29, 29)]) Nail(x, y);
                break;
            case Tile.EtabliCote:
                Each((x, y) => Tone(WoodDeep, Rnd(x / 2, y / 4) % 5 == 0 ? 0.8f : 0.72f));
                Panel(0, 0, 32, 7, (x, y) => Grained(x, y, Wood));
                Panel(1, 7, 6, 32, (x, y) => Grained(y, x, WoodDark));
                Panel(26, 7, 31, 32, (x, y) => Grained(y, x, WoodDark));
                Panel(6, 9, 26, 14, (x, y) => Grained(x, y, Wood));
                Panel(6, 23, 26, 27, (x, y) => Grained(x, y, WoodDark));
                // Des outils accrochés.
                Panel(10, 14, 12, 22, (_, _) => 0x8A5A3C); Panel(8, 14, 14, 17, (_, _) => Iron);
                Panel(20, 14, 22, 18, (_, _) => 0x8A5A3C); Panel(19, 18, 23, 22, (_, _) => IronLight);
                Nail(3, 2); Nail(27, 2);
                break;
            case Tile.Labour or Tile.LabourHumide:
            {
                var wet = tile == Tile.LabourHumide;
                Each((x, y) =>
                {
                    var row = y % 8;
                    var earth = wet ? 0x4A332B : 0x7A5542;
                    var by = row switch { 0 => 0.6f, 1 => 0.52f, 2 => 0.7f, 3 => 1.22f, 4 => 1.12f, _ => 1f };
                    var clod = Rnd(x / 2, y / 2) % 9;
                    return Tone(earth, by * (clod == 0 ? 0.82f : clod == 1 ? 1.14f : 1f));
                });
                for (var i = 0; i < 22; i++)
                {
                    int x = (int)(Rnd(i, 3) % 32), y = (int)(Rnd(i, 4) % 4) * 8 + (wet ? 1 : 4);
                    Put(x, y, wet ? 0x7FB8D8 : 0xA98868);
                    if (wet) Put(x + 1, y, 0x5A88B0);
                }
                break;
            }
            case Tile.BleSauvage: Crop(19, 0x8FA86A, 0xD9C77A, 4, true, false); break;
            case Tile.Pousse: Crop(12, 0x6FBF63, 0x8FD97A, 5, false, false); break;
            case Tile.BleJeune: Crop(18, 0x6FBF63, 0xB9D97A, 5, false, false); break;
            case Tile.BleMur: Crop(27, 0xC9A94E, 0xF2D47C, 5, true, true); break;
            case Tile.FourDessus or Tile.FourCote or Tile.FourFlanc:
                Stones(color, tile, 9, 0x4A4C56, 0x72747E, 0x80828C, 0x686A74);
                if (tile == Tile.FourDessus)
                {
                    Panel(9, 9, 23, 23, (_, _) => Iron);
                    Panel(11, 11, 21, 21, (x, y) => (x + y) % 3 == 0 ? 0x1F1A22 : 0x2E2830, false);
                    foreach (var (x, y) in ((int, int)[])[(14, 14), (17, 17), (13, 18), (18, 13)]) Put(x, y, 0xF08A2E, true);
                    break;
                }
                if (tile == Tile.FourFlanc)
                {
                    Panel(4, 3, 28, 7, (_, _) => Iron);
                    Nail(6, 4); Nail(24, 4);
                    break;
                }
                // La gueule du four : arche de fonte, braises et flammes.
                Panel(6, 13, 26, 30, (_, _) => Iron);
                Panel(8, 15, 24, 28, (_, _) => 0x1F1A22, false);
                for (var x = 9; x < 23; x++)
                {
                    var height = 2 + (int)(Rnd(x / 2, 5) % 6);
                    for (var k = 0; k < height; k++) Put(x, 25 - k, k < 2 ? 0xFFD070 : k < 4 ? 0xF08A2E : 0xC8482A, true);
                    if (x % 3 != 0) Put(x, 26, Rnd(x, 6) % 2 == 0 ? 0xF08A2E : 0x6E3A40, true);
                }
                for (var x = 11; x < 23; x += 4)
                for (var y = 16; y < 27; y++) Put(x, y, 0x3A3C46);
                Panel(4, 3, 28, 7, (_, _) => Iron);
                Nail(6, 4); Nail(24, 4);
                break;
            case Tile.Verre:
                // Un cadre fin, des coins sertis et deux reflets en biais ; le reste est transparent.
                for (var i = 0; i < 32; i++)
                {
                    Put(i, 0, 0xE4F6FF); Put(0, i, 0xE4F6FF); Put(i, 31, 0x9CC4E0); Put(31, i, 0x9CC4E0);
                    Put(i, 1, 0xCDE9FF, alpha: 150); Put(1, i, 0xCDE9FF, alpha: 150);
                }
                foreach (var (x, y) in ((int, int)[])[(2, 2), (28, 2), (2, 28), (28, 28)]) Panel(x, y, x + 2, y + 2, (_, _) => 0xB8DCF4);
                for (var i = 0; i < 11; i++) { Put(5 + i, 15 - i, 0xFFFFFF); Put(6 + i, 15 - i, 0xE4F6FF, alpha: 160); }
                for (var i = 0; i < 6; i++) Put(8 + i, 17 - i, 0xF5FBFF, alpha: 190);
                for (var i = 0; i < 8; i++) Put(19 + i, 27 - i, 0xF5FBFF, alpha: 190);
                break;
            case Tile.Porte:
                Each((x, y) => Grained(y, x, WoodDark));
                Panel(3, 2, 29, 30, (x, y) => x % 9 == 2 ? Tone(Wood, 0.66f) : Grained(y, x, 0xB89068));
                // Une fenêtre en ogive à petits carreaux, des ferrures et une poignée lumineuse.
                for (var y = 4; y < 15; y++)
                for (var x = 9; x < 23; x++)
                {
                    if (y < 8 && Math.Abs(x - 15.5) > 2 + (y - 4) * 1.6) continue;
                    var bar = x is 15 or 16 || y == 9;
                    Put(x, y, bar ? WoodDeep : (x + y) % 9 < 2 ? 0x8AB8E8 : 0x2B3F6A);
                }
                foreach (var y in (int[])[4, 24])
                {
                    for (var x = 3; x < 12; x++) { Put(x, y + 1, Iron); Put(x, y + 2, 0x3A3C46); }
                    Put(12, y + 1, Iron); Nail(4, y);
                }
                Panel(8, 18, 24, 22, (x, y) => Wood);
                Orb(25, 18, 2.2f, Turquoise, true);
                break;
            case Tile.BuissonBaies:
                for (var i = 0; i < 46; i++)
                {
                    int x = 4 + (int)(Rnd(i, 7) % 23), y = 13 + (int)(Rnd(i, 8) % 18);
                    if ((x - 16) * (x - 16) + (y - 22) * (y - 22) > 150) continue;
                    Leaf(x, y, i % 2 == 0 ? 1 : -1, 5, y < 19 ? 0x47A873 : y < 25 ? 0x38916A : 0x2A6A58);
                }
                for (var y = 24; y < 32; y++) { Put(15, y, WoodDeep); Put(16, y, WoodDark); }
                foreach (var (x, y) in ((int, int)[])[(9, 18), (21, 15), (15, 24), (24, 24), (16, 13)])
                {
                    Orb(x, y, 2.6f, 0xF0A03C, true);
                    Put(x - 1, y - 1, 0xFFF4C8, true);
                    Put(x, y - 3, 0x2F5A38);
                }
                break;
            case Tile.CoffreCote or Tile.CoffreDessus or Tile.CoffreDroite or Tile.CoffreGauche or Tile.CoffreDos:
                Each((x, y) => Grained(x, y, WoodDeep));
                for (var row = 0; row < 4; row++) Panel(1, 1 + row * 8, 31, 8 + row * 8, (x, y) => Grained(x, y, 0xB89068));
                // Deux cerclages de fer cloutés.
                foreach (var x in (int[])[4, 24])
                {
                    Panel(x, 0, x + 4, 32, (_, _) => Iron);
                    Nail(x + 1, 3); Nail(x + 1, 15); Nail(x + 1, 27);
                }
                // La jointure du couvercle fait le tour.
                if (tile != Tile.CoffreDessus) Panel(0, 11, 32, 13, (_, _) => Iron);
                if (tile == Tile.CoffreDos)
                {
                    // Deux grandes charnières, et une entretoise de fer en bas.
                    foreach (var x in (int[])[6, 20])
                    {
                        Panel(x, 6, x + 6, 11, (_, _) => IronLight);
                        Panel(x, 13, x + 6, 18, (_, _) => IronLight);
                        Panel(x, 10, x + 6, 14, (_, _) => Iron);
                        Nail(x + 1, 7); Nail(x + 3, 7); Nail(x + 1, 15); Nail(x + 3, 15);
                    }
                    Panel(8, 24, 24, 27, (_, _) => Iron);
                }
                if (tile is Tile.CoffreDroite or Tile.CoffreGauche)
                {
                    // Une poignée : deux attaches de fer et une corde tressée qui pend.
                    foreach (var x in (int[])[9, 19]) { Panel(x, 15, x + 4, 19, (_, _) => IronLight); Nail(x + 1, 16); }
                    for (var x = 10; x <= 21; x++)
                    {
                        var y = x is < 12 or > 19 ? 19 : x is < 14 or > 17 ? 21 : 22;
                        for (var k = 0; k < 3; k++) Put(x, y + k, (x + k) % 3 == 0 ? 0x8A6A40 : 0xC9A96A);
                    }
                }
                if (tile == Tile.CoffreGauche)
                {
                    // La marque des veilleurs, gravée sur une petite plaque.
                    Panel(12, 3, 20, 10, (_, _) => 0xD9C878);
                    foreach (var (x, y) in ((int, int)[])[(15, 4), (16, 4), (14, 6), (17, 6), (15, 8), (16, 8)]) Put(x, y, Turquoise, true);
                }
                if (tile == Tile.CoffreCote)
                {
                    Panel(12, 10, 20, 19, (_, _) => 0xD9C878);
                    Panel(14, 12, 18, 16, (_, _) => 0x2A2036, false);
                    Put(15, 13, Turquoise, true); Put(16, 13, Turquoise, true); Put(15, 14, Turquoise, true); Put(16, 14, 0x24A898, true);
                }
                break;
            case Tile.LitDessus:
                Each((x, y) => Grained(x, y, WoodDark));
                // L'oreiller, le drap rabattu et la couverture piquée de losanges.
                Panel(2, 2, 30, 30, (x, y) =>
                {
                    var diamond = (x + y) % 10 == 0 || (x - y + 40) % 10 == 0;
                    return diamond ? 0x8A76BA : Rnd(x / 2, y / 2) % 7 == 0 ? 0x624F90 : 0x6E5A9E;
                });
                Panel(5, 3, 27, 11, (x, y) => Rnd(x / 3, y / 2) % 6 == 0 ? 0xE4D8C0 : 0xF5ECD9);
                Panel(2, 12, 30, 15, (_, _) => 0xF5ECD9);
                for (var x = 3; x < 29; x += 4) Put(x, 13, Turquoise, true);
                foreach (var (x, y) in ((int, int)[])[(16, 22), (15, 23), (17, 23), (16, 24), (16, 21), (14, 23), (18, 23), (16, 25)]) Put(x, y, 0xF2D47C);
                break;
            case Tile.Autel:
                Stones(color, tile, 6, 0x8A84A0, 0xC9C3DA, 0xBDB6D0, 0xD6D1E6);
                for (var i = 0; i < 80; i++)
                foreach (var r in (float[])[12.5f, 8])
                    Put((int)MathF.Round(15.5f + r * MathF.Cos(i * MathF.Tau / 80)), (int)MathF.Round(15.5f + r * MathF.Sin(i * MathF.Tau / 80)), r > 10 ? Turquoise : 0x9B6CFF, true);
                // Une étoile de runes au centre.
                for (var k = 0; k < 8; k++)
                for (var d = 2; d < (k % 2 == 0 ? 8 : 6); d++)
                    Put((int)MathF.Round(15.5f + d * MathF.Cos(k * MathF.Tau / 8)), (int)MathF.Round(15.5f + d * MathF.Sin(k * MathF.Tau / 8)), k % 2 == 0 ? 0x9B6CFF : Turquoise, true);
                Orb(16, 16, 3, 0xE8E0FF, true);
                break;
            case Tile.AutelDorrun:
                // Granit sombre, un cercle d'or, et la marque du dieu : un pic et une montagne d'ambre.
                Stones(color, tile, 6, 0x5A4448, 0x8A6A6C, 0x7E6064, 0x967678);
                for (var x = 0; x < 32; x++)
                foreach (var y in (int[])[1, 2, 29, 30]) { Put(x, y, 0xE8B45A); Put(y, x, 0xE8B45A); }
                for (var i = 0; i < 90; i++)
                    Put((int)MathF.Round(15.5f + 11 * MathF.Cos(i * MathF.Tau / 90)), (int)MathF.Round(15.5f + 11 * MathF.Sin(i * MathF.Tau / 90)), 0xFFB347, true);
                for (var k = 0; k <= 7; k++)
                for (var x = 15 - k; x <= 16 + k; x++)
                    Put(x, 13 + k, k == 7 || x == 15 - k || x == 16 + k ? 0xFFD58A : 0xB87430, k == 7 || x == 15 - k || x == 16 + k);
                Orb(16, 10, 2.5f, 0xFFE8B0, true);
                break;
            case Tile.AutelYshael:
                // Bois sombre, neuf petites lanternes en cercle et la tête de la renarde.
                Stones(color, tile, 6, 0x4A2C20, 0x7A4A30, 0x6C4028, 0x885838);
                for (var x = 0; x < 32; x++)
                foreach (var y in (int[])[1, 2, 29, 30]) { Put(x, y, 0xFF5A9C); Put(y, x, 0xFF5A9C); }
                for (var k = 0; k < 9; k++)
                    Orb((int)MathF.Round(15.5f + 11 * MathF.Cos(k * MathF.Tau / 9)), (int)MathF.Round(15.5f + 11 * MathF.Sin(k * MathF.Tau / 9)), 1.6f, 0xFFD58A, true);
                for (var k = 0; k <= 8; k++)
                for (var x = 8 + k; x <= 23 - k; x++)
                    Put(x, 14 + k, k >= 5 ? 0xFFF0E0 : 0xFF8A50, true);
                for (var k = 0; k < 5; k++)
                for (var x = 0; x <= k; x++) { Put(9 + x, 9 + k, 0xFF8A50, true); Put(22 - x, 9 + k, 0xFF8A50, true); }
                Put(12, 17, 0x2A1810); Put(19, 17, 0x2A1810);
                break;
            case Tile.AutelOume:
                // Pierre pâle, trois ondes d'eau et une goutte.
                Stones(color, tile, 6, 0x6A8AA0, 0xA8C8DA, 0x98B8CC, 0xC0DCE8);
                foreach (var r in (float[])[13, 9.5f, 6])
                for (var i = 0; i < 90; i++)
                    Put((int)MathF.Round(15.5f + r * MathF.Cos(i * MathF.Tau / 90)), (int)MathF.Round(15.5f + r * MathF.Sin(i * MathF.Tau / 90)), r == 9.5f ? 0x8FFFF0 : 0x3CB4FF, true);
                for (var k = 0; k <= 4; k++)
                for (var x = 16 - k / 2; x <= 15 + k / 2; x++)
                    Put(x, 10 + k, 0xD8F4FF, true);
                Orb(16, 17, 3, 0xD8F4FF, true);
                break;
            case Tile.AutelSeil:
                // Roche blanche, une spirale de vent.
                Stones(color, tile, 6, 0x9AB0A8, 0xDCECE4, 0xCCE0D8, 0xEAF6F0);
                for (var x = 0; x < 32; x++)
                foreach (var y in (int[])[1, 2, 29, 30]) { Put(x, y, 0x58C8B0); Put(y, x, 0x58C8B0); }
                for (var i = 0; i < 200; i++)
                {
                    var (a, r) = (i / 200f * MathF.Tau * 2.5f, 1.5f + i / 200f * 10);
                    Put((int)MathF.Round(15.5f + r * MathF.Cos(a)), (int)MathF.Round(15.5f + r * MathF.Sin(a)), 0x2AA890, true);
                }
                Orb(16, 16, 2, 0xC8FFE4, true);
                break;
            case Tile.Lueur:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var wave = MathF.Sin((x + y) * MathF.Tau / 16) + MathF.Sin((x - y) * MathF.Tau / 32);
                    Put(x, y, wave > 0.9f ? 0xFFFFFF : wave > 0 ? 0xDFFFF8 : wave > -0.9f ? 0xA8F5E8 : 0x7CE8D8, true);
                }
                break;
            case Tile.Liane:
                for (var y = 0; y < 32; y++)
                {
                    var x = 15 + (int)MathF.Round(3 * MathF.Sin(y * MathF.Tau / 32));
                    var twin = 17 - (int)MathF.Round(3 * MathF.Sin(y * MathF.Tau / 32));
                    Put(twin, y, 0x256458);
                    Put(x, y, 0x3E9E7A); Put(x + 1, y, 0x2F7F68);
                    if (y % 8 == 3) Leaf(x + (y % 16 == 3 ? -1 : 2), y, y % 16 == 3 ? -1 : 1, 8, 0x47A873);
                }
                foreach (var y in (int[])[9, 25]) Orb(20, y, 1.6f, 0x8FFFF0, true);
                break;
            case Tile.LanternePendante:
                for (var y = 0; y < 13; y++) { Put(15 + y / 3 % 2, y, 0x3E9E7A); Put(16 + y / 3 % 2, y, 0x2F7F68); }
                Leaf(17, 5, 1, 7, 0x47A873);
                Leaf(14, 9, -1, 6, 0x38916A);
                Orb(16, 21, 7.5f, 0xC79BFF, true);
                Orb(15, 20, 4, 0xFFF2B8, true);
                // La coiffe et les pétales ouverts dessous.
                for (var x = 11; x < 22; x++) { Put(x, 13 + Math.Abs(x - 16) / 3, 0x3E9E7A); Put(x, 14 + Math.Abs(x - 16) / 3, 0x2A6A58); }
                foreach (var x in (int[])[12, 16, 20])
                    for (var k = 0; k < 3; k++) Put(x + (x - 16) * k / 6, 28 + k, k == 2 ? 0xE8D0FF : 0x9A62D8, true);
                break;
            case Tile.RonceBraise:
                for (var branch = 0; branch < 5; branch++)
                {
                    var lean = (int)(Rnd(branch, 9) % 17) - 8;
                    var height = 18 + (int)(Rnd(branch, 10) % 9);
                    for (var i = 0; i < height; i++)
                    {
                        var x = 16 + lean * i * i / (height * height) + (i / 5 % 2);
                        Put(x, 31 - i, 0x8A4A50); Put(x + 1, 31 - i, 0x4A242C);
                        if (i % 5 == 2) { var side = (i / 5 + branch) % 2 == 0 ? 1 : -1; Put(x + side * 2, 30 - i, 0xC87860); Put(x + side, 31 - i, 0x9C5A4A); }
                    }
                    Orb(16 + lean + (height / 5 % 2), 31 - height, 2, branch % 2 == 0 ? 0xFF8A4A : 0xFFB648, true);
                }
                break;
            case Tile.Cristal:
                // Des prismes dressés côte à côte, chacun avec sa face claire et sa face sombre.
                Each((x, y) => 0x2E3A78);
                for (var i = 0; i < 12; i++)
                {
                    int cx = (int)(Rnd(i, 11) % 32), cy = (int)(Rnd(i, 12) % 32), half = 3 + (int)(Rnd(i, 13) % 3), tall = 9 + (int)(Rnd(i, 14) % 9);
                    var tone = (Rnd(i, 15) % 3) switch { 0 => 0x4AB4DA, 1 => 0x7A6AD8, _ => 0x5292E8 };
                    for (var y = 0; y < tall; y++)
                    {
                        var w = y < half ? y + 1 : half;
                        for (var x = -w; x <= w; x++)
                        {
                            var edge = x == -w || y == 0;
                            var c = edge ? 0xCFF8FF : x < 0 ? Tone(tone, 1.18f) : x == 0 ? 0x9FF0FF : Tone(tone, 0.76f);
                            color.Set((cx + x) & 31, (cy + y) & 31, c);
                            glow.Set((cx + x) & 31, (cy + y) & 31, edge || x == 0 ? Tone(c, 0.9f) : Tone(c, 0.28f));
                        }
                    }
                }
                break;
            case Tile.ChampignonPhare:
                for (var y = 14; y < 32; y++)
                for (var x = 13; x < 20; x++)
                {
                    if (y < 28 && (x < 14 || x > 18)) continue;
                    Put(x, y, x < 15 ? 0xF0ECFA : x > 17 ? 0x9A92B0 : 0xC9C3DA);
                }
                for (var y = 3; y < 17; y++)
                for (var x = 1; x < 32; x++)
                {
                    var d = (x - 16) * (x - 16) / 225f + (y - 16) * (y - 16) / 169f;
                    if (d > 1) continue;
                    var spot = ((x - 9) * (x - 9) + (y - 10) * (y - 10) < 6) || ((x - 19) * (x - 19) + (y - 7) * (y - 7) < 7) || ((x - 24) * (x - 24) + (y - 13) * (y - 13) < 4);
                    Put(x, y, spot ? 0xFFF0FF : y > 14 ? 0x8A2A78 : x + y < 22 ? 0xF07CDC : x + y > 36 ? 0xA83C98 : 0xD65CC0, true);
                }
                for (var x = 3; x < 30; x += 3) Put(x, 17, 0xF2A6E8, true);
                foreach (var (x, y) in ((int, int)[])[(6, 22), (26, 20), (9, 28), (23, 26)]) Put(x, y, 0xFFC8F8, true);
                break;
            case Tile.Lave:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    // Des coulées qui ondulent, des plaques refroidies et des bouillons.
                    var flow = MathF.Sin((x + 3 * MathF.Sin(y * MathF.Tau / 32)) * MathF.Tau / 16) + MathF.Sin((y + 2 * MathF.Sin(x * MathF.Tau / 16)) * MathF.Tau / 32);
                    var crust = Rnd(x / 4, y / 4, 16) % 11 == 0 && Rnd(x / 2, y / 2, 17) % 4 != 0;
                    var c = crust ? 0x8A2E24 : flow > 1.2f ? 0xFFD060 : flow > 0.5f ? 0xF7A23C : flow > -0.6f ? 0xE86E2E : 0xC2472A;
                    Put(x, y, c, true);
                }
                foreach (var (x, y) in ((int, int)[])[(7, 9), (23, 21), (15, 28)])
                {
                    Orb(x, y, 2.4f, 0xFFC850, true);
                    Put(x - 1, y - 1, 0xFFF4C0, true);
                }
                break;
            case Tile.LanternePerdue:
                Each((x, y) => Grained(x, y, 0x6E3A40));
                foreach (var (x0, y0) in ((int, int)[])[(3, 3), (18, 3), (3, 18), (18, 18)])
                    for (var y = y0; y < y0 + 11; y++)
                    for (var x = x0; x < x0 + 11; x++)
                    {
                        var d = Math.Abs(x - x0 - 5) + Math.Abs(y - y0 - 5);
                        Put(x, y, d < 2 ? 0xFFFFFF : d < 5 ? 0xC8FFF4 : d < 8 ? 0x8FFFF0 : 0x4FC8C0, true);
                    }
                for (var i = 0; i < 32; i++) { Put(i, 15, 0x9C5A4A); Put(i, 16, 0x4A242C); Put(15, i, 0x9C5A4A); Put(16, i, 0x4A242C); }
                foreach (var (x, y) in ((int, int)[])[(1, 1), (29, 1), (1, 29), (29, 29), (15, 15)]) Nail(x, y);
                break;
            case Tile.Nenuphar:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    float dx = x - 15.5f, dy = y - 15.5f, d = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
                    var vein = MathF.Abs(MathF.IEEERemainder(a, MathF.Tau / 9)) * d < 0.7f;
                    Put(x, y, vein ? 0x4FC8A0 : d > 14 ? 0x1E5A52 : Rnd(x / 2, y / 2) % 6 == 0 ? 0x3FA88C : 0x2B7A6C);
                    var petal = 5.5f + 3.5f * MathF.Abs(MathF.Cos(a * 4));
                    if (d < petal) Put(x, y, d > petal - 1.2f ? 0xFFD8F8 : d > 5 ? 0xF2A6E8 : 0xC878C8, true);
                    if (d < 3) Put(x, y, d < 1.5f ? 0xFFFFFF : 0xFFF2C0, true);
                }
                break;
            case Tile.Roseau:
                for (var stem = 0; stem < 6; stem++)
                {
                    var x = 2 + stem * 5;
                    var top = 2 + (int)(Rnd(stem, 18) % 12);
                    var lean = stem % 2;
                    for (var y = top; y < 32; y++)
                    {
                        var bend = y < 14 ? lean : 0;
                        Put(x + bend, y, y % 9 == 0 ? 0xB0D89C : 0x72AC7C); Put(x + bend + 1, y, 0x477A58);
                    }
                    if (stem % 3 == 1) Leaf(x + 1, 24, 1, 6, 0x5E9468);
                    for (var y = top + 1; y < top + 8; y++)
                    for (var w = -1; w <= 1; w++)
                        Put(x + w + lean, y, w < 0 ? 0xD0AAF4 : w == 0 ? 0xB58AE0 : 0x7A58B0, w < 1 && y % 2 == 0);
                    Put(x + lean, top - 1, 0xF0E0FF, true);
                }
                break;
            case Tile.Eau:
                for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    // Des rides qui se croisent : leurs crêtes accrochent la lumière.
                    var wave = MathF.Sin((y * 2 + 3 * MathF.Sin(x * MathF.Tau / 16)) * MathF.Tau / 32) + 0.7f * MathF.Sin((x + y) * MathF.Tau / 16);
                    Put(x, y, wave > 1.35f ? 0x8AD8EC : wave > 0.8f ? 0x3C98C0 : wave > -0.4f ? 0x2378B0 : 0x1B669C, alpha: wave > 1.35f ? 205 : 170);
                }
                break;
            case Tile.HerbeLueur:
                for (var blade = 0; blade < 10; blade++)
                {
                    var r = Rnd(blade, 19);
                    int x = 3 + blade * 26 / 10, height = 9 + (int)(r % 17), lean = (int)((r >> 8) % 9) - 4;
                    for (var i = 0; i < height; i++)
                    {
                        var px = x + lean * i * i / (height * height);
                        var tip = i >= height - 3;
                        Put(px, 31 - i, tip ? 0x8FFFF0 : i < height / 3 ? 0x2F7F68 : 0x46AE84, tip);
                        if (i < height * 2 / 3) Put(px + 1, 31 - i, 0x256458);
                    }
                    if (blade % 3 == 0) Orb(x + lean, 31 - height, 1.6f, 0xC8FFF4, true);
                }
                break;
            case Tile.Lanterne:
                Each((x, y) => Grained(x, y, 0x4A3A33));
                Panel(1, 1, 31, 31, (_, _) => 0x6A5444);
                for (var y = 4; y < 28; y++)
                for (var x = 4; x < 28; x++)
                {
                    var d = MathF.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 17) * (y - 17));
                    Put(x, y, d < 4 ? 0xFFFCE0 : d < 8 ? 0xFFF2B8 : d < 12 ? 0xF8D684 : 0xE8AE58, true);
                }
                // Les croisillons de la lanterne et la flamme.
                for (var i = 4; i < 28; i++) { Put(15, i, 0x4A3A33); Put(16, i, 0x6A5444); glow.Set(15, i, 0); glow.Set(16, i, 0); Put(i, 9, 0x4A3A33); glow.Set(i, 9, 0); }
                Orb(12, 19, 2.6f, 0xFFB648, true); Orb(19, 19, 2.6f, 0xFFB648, true);
                foreach (var (x, y) in ((int, int)[])[(12, 16), (19, 16)]) Put(x, y, 0xFFF4C0, true);
                foreach (var (x, y) in ((int, int)[])[(2, 2), (28, 2), (2, 28), (28, 28)]) Nail(x, y);
                break;
        }
    }
}
