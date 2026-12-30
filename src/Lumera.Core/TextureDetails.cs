namespace Lumera.Core;

/// <summary>
/// Les textures détaillées des matières du monde : relief éclairé d'en haut à gauche, brins, feuilles,
/// cailloux, veines. Tout se raccorde d'un bloc à l'autre (les coordonnées bouclent sur 32).
/// </summary>
public static partial class Textures
{
    private static uint Dice(Tile tile, int salt, int i, int j = 0) => Noise.Hash(700 + salt * 97 + (int)tile, i, j, 0);

    private static int Tone(int rgb, float by)
    {
        int C(int shift) => Math.Clamp((int)(((rgb >> shift) & 255) * by), 0, 255) << shift;
        return C(16) | C(8) | C(0);
    }

    /// <summary>Des cailloux serrés : chacun a sa teinte, un bord clair en haut et une ombre en bas.</summary>
    private static void Stones(Image32 image, Tile tile, int count, int mortar, params int[] tones)
    {
        var centers = new (float X, float Y)[count];
        var side = (int)MathF.Ceiling(MathF.Sqrt(count));
        for (var i = 0; i < count; i++)
        {
            var r = Dice(tile, 1, i);
            centers[i] = ((i % side + (r % 100) / 100f) * 32f / side, (i / side + ((r >> 8) % 100) / 100f) * 32f / side);
        }

        var cell = new int[32, 32];
        var edge = new bool[32, 32];
        for (var x = 0; x < 32; x++)
        for (var y = 0; y < 32; y++)
        {
            float first = float.MaxValue, second = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                // La distance fait le tour de la texture, et les pierres sont un peu plus larges que hautes.
                var dx = MathF.Abs(x - centers[i].X);
                var dy = MathF.Abs(y - centers[i].Y);
                (dx, dy) = (MathF.Min(dx, 32 - dx), MathF.Min(dy, 32 - dy) * 1.3f);
                var d = MathF.Max(dx, dy) * 0.6f + (dx + dy) * 0.4f;
                if (d < first) (first, second, cell[x, y]) = (d, first, i);
                else if (d < second) second = d;
            }
            edge[x, y] = second - first < 0.9f;
        }

        for (var x = 0; x < 32; x++)
        for (var y = 0; y < 32; y++)
        {
            var id = cell[x, y];
            var tone = tones[Dice(tile, 2, id) % tones.Length];
            var speck = Dice(tile, 3, x, y) % 9;
            var lit = cell[(x + 31) & 31, y] != id || cell[x, (y + 31) & 31] != id;
            var shaded = cell[(x + 1) & 31, y] != id || cell[x, (y + 1) & 31] != id;
            image.Set(x, y, edge[x, y] ? mortar : lit ? Tone(tone, 1.14f) : shaded ? Tone(tone, 0.84f) : speck == 0 ? Tone(tone, 0.93f) : speck == 1 ? Tone(tone, 1.06f) : tone);
        }
    }

    /// <summary>Une prairie vue de dessus : touffes de brins, ombres, petites fleurs et lucioles.</summary>
    private static void Meadow(Image32 color, Image32 glow, Tile tile, int ground, int blade, int tip, int shadow, int sparks, int spark, int flower)
    {
        for (var x = 0; x < 32; x++)
        for (var y = 0; y < 32; y++)
            color.Set(x, y, Dice(tile, 1, x / 2, y / 2) % 4 == 0 ? shadow : ground);
        for (var i = 0; i < 120; i++)
        {
            var r = Dice(tile, 2, i);
            int x = (int)(r % 32), y = (int)((r >> 6) % 32), height = 2 + (int)((r >> 12) % 3), lean = (int)((r >> 15) % 3) - 1;
            color.Set(x + 1, y + 1, shadow);
            for (var k = 0; k < height; k++) color.Set(x + (k >= height - 1 ? lean : 0), y - k, k == height - 1 ? tip : blade);
        }
        for (var i = 0; i < 4; i++)
        {
            var r = Dice(tile, 3, i);
            int x = (int)(r % 32), y = (int)((r >> 8) % 32);
            foreach (var (dx, dy) in ((int, int)[])[(1, 0), (0, 1), (-1, 0), (0, -1)]) color.Set(x + dx, y + dy, flower);
            color.Set(x, y, 0xFFF4B0);
            color.Set(x + 1, y + 1, shadow);
        }
        for (var i = 0; i < sparks; i++)
        {
            var r = Dice(tile, 4, i);
            int x = (int)(r % 32), y = (int)((r >> 8) % 32);
            color.Set(x, y, spark);
            glow.Set(x, y, spark);
        }
    }

    /// <summary>Le côté d'un bloc herbeux : la terre, et l'herbe qui déborde en franges.</summary>
    private static void Overhang(Image32 color, Tile tile, int soil, int grass, int tip, int shadow)
    {
        Stones(color, tile, 22, Tone(soil, 0.72f), soil, Tone(soil, 1.12f), Tone(soil, 0.88f));
        for (var x = 0; x < 32; x++)
        {
            // L'herbe retombe jusqu'à mi-bloc : sur une pente douce, on ne voit plus de longues bandes de terre.
            var depth = 13 + (int)(Dice(tile, 5, x / 2) % 5) + (Dice(tile, 6, x) % 7 == 0 ? 5 : 0);
            for (var y = 0; y < depth; y++)
                color.Set(x, y, y == 0 || Dice(tile, 7, x, y) % 5 == 0 ? tip : y >= depth - 2 ? Tone(grass, 0.82f) : grass);
            color.Set(x, depth, shadow);
        }
    }

    /// <summary>
    /// Des bouquets de feuilles pointues, éclairés par le dessus, avec des creux sombres entre eux :
    /// de loin le feuillage a du relief, de près on voit chaque feuille.
    /// </summary>
    private static void Leaves(Image32 color, Image32 glow, Tile tile, int back, int leaf, int light, int sparks, int spark)
    {
        var deep = Tone(back, 0.72f);
        for (var x = 0; x < 32; x++)
        for (var y = 0; y < 32; y++) color.Set(x, y, Dice(tile, 1, x / 2, y / 2) % 3 == 0 ? back : deep);
        // Une feuille : une amande de 7 × 4 pointée selon sa direction, avec sa nervure et son ombre portée.
        void Blade(int cx, int cy, int dx, int dy, float tone)
        {
            for (var t = -1; t <= 5; t++)
            {
                var half = t is -1 or 5 ? 0 : t is 1 or 2 or 3 ? 2 : 1;
                for (var w = -half; w <= half; w++)
                {
                    int x = (cx + dx * t - dy * w + 64) % 32, y = (cy + dy * t + dx * w + 64) % 32;
                    var lit = dy * t + dx * w < dy * t ? light : leaf;
                    color.Set(x, y, Tone(w == 0 && t is > 0 and < 4 ? Tone(light, 1.08f) : lit, tone));
                    color.Set(x, (y + 1) % 32 == y ? y : (y + 1) % 32, t == -1 ? Tone(lit, tone) : Tone(back, 0.85f));
                    color.Set(x, y, Tone(w == 0 && t is > 0 and < 4 ? Tone(light, 1.08f) : lit, tone));
                }
            }
        }
        ReadOnlySpan<(int X, int Y)> turns = [(1, 0), (0, 1), (-1, 0), (0, -1)];
        for (var i = 0; i < 16; i++)
        {
            var r = Dice(tile, 2, i);
            int cx = i % 4 * 8 + 4 + (int)(r % 5) - 2 + (i / 4 % 2) * 4, cy = i / 4 * 8 + 4 + (int)((r >> 4) % 5) - 2;
            var tone = 0.86f + (r >> 9) % 4 * 0.08f;
            var first = (int)((r >> 12) % 4);
            // Trois feuilles en éventail ; la dernière, posée dessus, est la plus claire.
            for (var k = 0; k < 3; k++)
            {
                var (dx, dy) = turns[(first + k * (k == 2 ? 1 : 1)) % 4];
                Blade(cx, cy, dx, dy, tone * (0.82f + 0.14f * k));
            }
        }
        for (var i = 0; i < sparks; i++)
        {
            var r = Dice(tile, 3, i);
            int x = (int)(r % 31), y = (int)((r >> 8) % 31);
            foreach (var (dx, dy) in ((int, int)[])[(0, 0), (1, 0), (0, 1), (1, 1)])
            {
                color.Set(x + dx, y + dy, spark);
                glow.Set(x + dx, y + dy, spark);
            }
        }
    }

    /// <summary>Une écorce : des côtes verticales bombées, coupées de crevasses.</summary>
    private static void Bark(Image32 color, Tile tile, int main, int crease)
    {
        // Le fond d'abord : les côtes ondulent, rien ne doit rester vide entre elles.
        for (var fx = 0; fx < 32; fx++)
        for (var fy = 0; fy < 32; fy++)
            color.Set(fx, fy, crease);
        var x = 0;
        for (var rib = 0; x < 32; rib++)
        {
            var width = Math.Min(32 - x, 4 + (int)(Dice(tile, 1, rib) % 3));
            var tone = 0.9f + (Dice(tile, 2, rib) % 5) * 0.05f;
            for (var dx = 0; dx < width; dx++)
            for (var y = 0; y < 32; y++)
            {
                var wave = (int)(Dice(tile, 3, rib, (y + (int)(Dice(tile, 4, rib) % 9)) / 6 % 6) % 3) - 1;
                var round = dx == 0 ? 0.72f : dx == 1 ? 1.16f : dx == width - 1 ? 0.84f : 1;
                var split = Dice(tile, 5, rib, (y + rib * 5) / 2 % 16) % 9 == 0;
                color.Set(x + dx + wave, y, split ? crease : Tone(main, tone * round * (Dice(tile, 6, x + dx, y / 3) % 6 == 0 ? 0.9f : 1)));
            }
            x += width;
        }
    }

    /// <summary>La coupe d'un tronc : cernes inégaux, cœur sombre, fentes et couronne d'écorce.</summary>
    private static void Rings(Image32 color, Tile tile, int bark, int wood, int dark)
    {
        for (var x = 0; x < 32; x++)
        for (var y = 0; y < 32; y++)
        {
            float dx = x - 15.5f, dy = y - 15.5f;
            var d = MathF.Max(MathF.Abs(dx), MathF.Abs(dy)) * 0.75f + MathF.Sqrt(dx * dx + dy * dy) * 0.25f;
            d += (Dice(tile, 1, x / 4, y / 4) % 3 - 1f) * 0.5f;
            var ring = (int)d % 3 == 0;
            color.Set(x, y, d >= 13.5f ? Tone(bark, Dice(tile, 2, x, y) % 4 == 0 ? 0.75f : 1) : d < 1.8f ? dark : ring ? dark : d > 12 ? Tone(wood, 1.12f) : wood);
        }
        for (var i = 0; i < 11; i++) color.Set(17 + i, 16 - i / 4, Tone(dark, 0.75f));
        for (var i = 0; i < 7; i++) color.Set(14 - i / 3, 17 + i, Tone(dark, 0.75f));
    }

    /// <summary>Des strates de roche tendre, ondulées, chacune avec sa lèvre claire et son ombre.</summary>
    private static void Strata(Image32 color, Tile tile, int main, int light, int joint)
    {
        for (var x = 0; x < 32; x++)
        {
            var wave = (int)MathF.Round(MathF.Sin(x * MathF.Tau / 32) * 1.4f + MathF.Sin(x * MathF.Tau / 16 + 1) * 0.7f);
            for (var y = 0; y < 32; y++)
            {
                var v = (y + wave + 64) % 32;
                var layer = v < 7 ? 0 : v < 12 ? 1 : v < 21 ? 2 : v < 25 ? 3 : 4;
                var first = v is 0 or 7 or 12 or 21 or 25;
                var last = v is 6 or 11 or 20 or 24 or 31;
                var tone = layer % 2 == 0 ? main : light;
                if (Dice(tile, 1, x, y) % 7 == 0) tone = Tone(tone, 0.92f);
                color.Set(x, y, last ? joint : first ? Tone(tone, 1.14f) : tone);
            }
        }
        for (var i = 0; i < 9; i++)
        {
            var r = Dice(tile, 2, i);
            int x = (int)(r % 32), y = (int)((r >> 8) % 32);
            color.Set(x, y, Tone(light, 1.2f));
            color.Set(x + 1, y, light);
            color.Set(x, y + 1, joint);
            color.Set(x + 1, y + 1, joint);
        }
    }

    /// <summary>Quatre planches veinées, clouées, avec leurs joints.</summary>
    private static void Boards(Image32 color, Tile tile, int wood, int joint)
    {
        for (var plank = 0; plank < 4; plank++)
        {
            var end = (int)(Dice(tile, 1, plank) % 32);
            var tone = 0.92f + (Dice(tile, 2, plank) % 4) * 0.05f;
            for (var x = 0; x < 32; x++)
            for (var row = 0; row < 8; row++)
            {
                var y = plank * 8 + row;
                var wave = (int)MathF.Round(MathF.Sin((x + plank * 11) * MathF.Tau / 32) * 1.2f);
                var grain = (row + wave) is 2 or 5 && Dice(tile, 3, (x + plank * 5) / 5, row + plank * 8) % 3 != 0;
                var c = row == 7 || x == end ? joint : row == 0 || x == (end + 1) % 32 ? Tone(wood, tone * 1.14f)
                    : grain ? Tone(wood, tone * 0.84f) : row == 6 ? Tone(wood, tone * 0.9f) : Tone(wood, tone);
                color.Set(x, y, c);
            }
            foreach (var nail in (int[])[end + 3, end - 3])
            {
                color.Set(nail, plank * 8 + 3, Tone(joint, 0.7f));
                color.Set(nail, plank * 8 + 2, Tone(wood, 1.3f));
            }
        }
    }

    /// <summary>Des cristaux de minerai sertis dans la pierre : contour sombre, deux facettes et un éclat.</summary>
    private static void Gems(Image32 color, Image32 glow, Tile tile, int main, int shine)
    {
        Stones(color, Tile.Pierre, 14, 0x5F616B, 0x7E8089, 0x898C95, 0x767882);
        (int X, int Y, int H)[] spots = [(6, 8, 5), (21, 5, 4), (14, 18, 6), (26, 21, 5), (5, 26, 4)];
        foreach (var (x, y, h) in spots)
        {
            for (var dy = -h; dy <= h; dy++)
            {
                var half = Math.Max(0, (h - Math.Abs(dy)) * 2 / 3);
                for (var dx = -half - 1; dx <= half + 1; dx++)
                {
                    var px = x + dx + dy / 3;
                    if (Math.Abs(dx) > half) { color.Set(px, y + dy, 0x3A3C48); continue; }
                    var c = dx < 0 ? shine : dx == 0 && dy < 0 ? 0xFFFFFF : main;
                    color.Set(px, y + dy, dy > h / 2 ? Tone(c, 0.75f) : c);
                    glow.Set(px, y + dy, Tone(main, dx < 0 ? 1f : 0.7f));
                }
            }
        }
    }

    /// <summary>Redessine en détail les matières du monde. Faux si la texture n'est pas concernée.</summary>
    private static bool DrawRich(Tile tile, Image32 color, Image32 glow)
    {
        switch (tile)
        {
            case Tile.HerbeDessus: Meadow(color, glow, tile, 0x3F8F4E, 0x5BAE58, 0x8FD46C, 0x2C7046, 12, 0x38E8D0, 0xD9A6FF); break;
            case Tile.Mousse: Meadow(color, glow, tile, 0x1F7A78, 0x2C948C, 0x56BCA8, 0x17605E, 22, 0x38E8D0, 0xB58AE0); break;
            case Tile.HerbeBrume: Meadow(color, glow, tile, 0x9FC4D6, 0xBCDAE8, 0xE4F4FA, 0x7FA6BC, 7, 0xCDE9FF, 0xF2F6FF); break;
            case Tile.HerbeCote: Overhang(color, tile, 0x6B4A39, 0x4C9C54, 0x86CC68, 0x3E2A22); break;
            case Tile.MousseCote: Overhang(color, tile, 0x5C4036, 0x1F7A78, 0x4AB09C, 0x34241F); break;
            case Tile.BrumeCote: Overhang(color, tile, 0x6F7F9C, 0x9FC4D6, 0xDCEEF6, 0x4A5672); break;
            case Tile.Terre:
                Stones(color, tile, 26, 0x553A2E, 0x6B4A39, 0x7A5542, 0x634433, 0x704E3C);
                for (var i = 0; i < 6; i++)
                {
                    var r = Dice(tile, 9, i);
                    color.Set((int)(r % 32), (int)((r >> 8) % 32), 0xA8876A);
                }
                break;
            case Tile.Pierre: Stones(color, tile, 13, 0x5F616B, 0x7E8089, 0x898C95, 0x767882, 0x848690); break;
            case Tile.PierrePlume: Stones(color, tile, 13, 0xA29EC2, 0xC9C6DE, 0xD6D3EA, 0xBEBBD6); break;
            case Tile.Vase:
                Stones(color, tile, 9, 0x171F38, 0x1B2440, 0x222D4E, 0x1E2846);
                break;
            case Tile.Ardoise:
                Strata(color, tile, 0x3B3D52, 0x45485F, 0x292A3A);
                break;
            case Tile.CoeurDuMonde:
                Stones(color, tile, 11, 0x0B0914, 0x171325, 0x1F1A33, 0x130F20);
                Sparks(color, glow, tile, 14, 0x4AA8FF);
                break;
            case Tile.Sable or Tile.SableAmbre:
                var (sand, pale, deep) = tile == Tile.Sable ? (0xE3CF9C, 0xF2E4BC, 0xCBB47C) : (0xD99A55, 0xEDB978, 0xBC7C3C);
                for (var x = 0; x < 32; x++)
                for (var y = 0; y < 32; y++)
                {
                    var ripple = (y + (int)MathF.Round(MathF.Sin(x * MathF.Tau / 32 * 2) * 1.6f) + 32) % 8;
                    var r = Dice(tile, 1, x, y) % 12;
                    color.Set(x, y, r == 0 ? pale : r == 1 ? deep : ripple == 0 ? Tone(sand, 1.08f) : ripple == 1 ? Tone(sand, 0.91f) : sand);
                }
                if (tile == Tile.SableAmbre) Sparks(color, glow, tile, 5, 0xFF7FA8);
                break;
            case Tile.GresAmbre: Strata(color, tile, 0xC9713A, 0xD98548, 0xA8552A); break;
            case Tile.GresRose: Strata(color, tile, 0xC4687A, 0xD57C8C, 0xA04E62); break;
            case Tile.GresSombre:
                Strata(color, tile, 0x6E3A40, 0x7C454A, 0x522930);
                Sparks(color, glow, tile, 6, 0xFF8A4A);
                break;
            case Tile.RocheBrume:
                for (var x = 0; x < 32; x++)
                for (var y = 0; y < 32; y++)
                {
                    // Des orgues de pierre : colonnes verticales cassées à des hauteurs différentes.
                    var column = x / 5 % 6;
                    var at = (y + (int)(Dice(tile, 1, column) % 32)) % 32;
                    var dx = x % 5;
                    var tone = Dice(tile, 2, column, at / 14) % 2 == 0 ? 0x7C8CA8 : 0x71819E;
                    color.Set(x, y, at % 14 == 0 || dx == 4 ? 0x505E7C : at % 14 == 1 || dx == 0 ? Tone(tone, 1.16f)
                        : Dice(tile, 3, x, y) % 9 == 0 ? Tone(tone, 0.9f) : tone);
                }
                break;
            case Tile.TroncCote: Bark(color, tile, 0x9A7F64, 0x5A4334); break;
            case Tile.TroncSombreCote: Bark(color, tile, 0x5E4538, 0x2E211E); break;
            case Tile.TroncArgentCote:
                Bark(color, tile, 0xDDE0E6, 0xAAB0BE);
                // Les traits sombres du bouleau.
                for (var i = 0; i < 16; i++)
                {
                    var r = Dice(tile, 9, i);
                    var length = 2 + (int)(r % 6);
                    for (var k = 0; k < length; k++) color.Set((int)((r >> 4) % 32 + k) % 32, i * 2, k == 0 || k == length - 1 ? 0x6A6A76 : 0x3A3844);
                }
                break;
            case Tile.FeuillageClair: Leaves(color, glow, tile, 0x3F6B34, 0x6FAA48, 0xA9DC6C, 4, 0xF4F7A0); break;
            case Tile.FeuillageDore: Leaves(color, glow, tile, 0x70401C, 0xBE7A2C, 0xEFB84C, 6, 0xFFE08A); break;
            case Tile.VouteCote:
                Bark(color, tile, 0x52405A, 0x2E2234);
                // La sève lumineuse court dans une crevasse.
                for (var y = 0; y < 32; y++)
                {
                    var x = 11 + (int)MathF.Round(MathF.Sin(y * MathF.Tau / 32) * 2);
                    if (Dice(tile, 8, y / 3) % 4 == 0) continue;
                    color.Set(x, y, 0xB58AFF);
                    glow.Set(x, y, 0x9B6CFF);
                }
                break;
            case Tile.TroncBout: Rings(color, tile, 0x7C634C, 0xD3B78F, 0xAA8A66); break;
            case Tile.VouteBout: Rings(color, tile, 0x4E3E52, 0x9C7E9A, 0x6E546E); break;
            case Tile.Feuillage: Leaves(color, glow, tile, 0x184A3C, 0x2F8264, 0x52B47C, 5, 0x9B6CFF); break;
            case Tile.FeuillageVoute: Leaves(color, glow, tile, 0x16384C, 0x2A6C7A, 0x4C8CA0, 13, 0x38E8D0); break;
            case Tile.AiguillesPin:
                for (var x = 0; x < 32; x++)
                for (var y = 0; y < 32; y++) color.Set(x, y, 0x1C4652);
                for (var i = 0; i < 130; i++)
                {
                    var r = Dice(tile, 1, i);
                    int x = (int)(r % 32), y = (int)((r >> 6) % 32), way = (r >> 12) % 2 == 0 ? 1 : -1;
                    var tone = Tone(0x3C848C, 0.75f + 0.5f * i / 130);
                    for (var k = 0; k < 4; k++) color.Set(x + k * way, y + k, k == 0 && i % 5 == 0 ? 0xA8DCE4 : tone);
                }
                break;
            case Tile.Planches: Boards(color, tile, 0xC39A70, 0x6E5038); break;
            case Tile.Lunargent: Gems(color, glow, tile, 0x4AA8FF, 0xBDE2FF); break;
            case Tile.AmbreBraise: Gems(color, glow, tile, 0xF08A2E, 0xFFD27A); break;
            default: return false;
        }
        return true;
    }
}
