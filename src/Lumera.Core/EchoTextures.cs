namespace Lumera.Core;

/// <summary>Les cristaux de la résonance, les ponts de lumière et le diapason.</summary>
public static partial class Textures
{
    private static bool DrawEcho(Tile tile, Image32 color, Image32 glow)
    {
        if (tile is < Tile.EchoTurquoiseEteint or > Tile.Diapason) return false;
        ReadOnlySpan<int> tones = [0x38E8D0, 0x9B6CFF, 0x4AA8FF];

        if (tile == Tile.Diapason)
        {
            // Deux branches de lunargent, un manche de bois, et la note qui s'en échappe.
            for (var y = 4; y < 19; y++)
            foreach (var x in (ReadOnlySpan<int>)[11, 12, 19, 20])
                color.Set(x, y, x is 11 or 19 ? 0xE8F4FF : 0x9AAFC4);
            for (var x = 11; x <= 20; x++)
            for (var y = 18; y < 21; y++) color.Set(x, y, 0xC4D6E8);
            for (var y = 21; y < 29; y++)
            for (var x = 15; x <= 16; x++) color.Set(x, y, x == 15 ? 0xC79F74 : 0x7C5D43);
            foreach (var (x, y) in ((int, int)[])[(15, 5), (16, 9), (15, 13), (16, 2)])
            {
                color.Set(x, y, 0x38E8D0);
                glow.Set(x, y, 0x38E8D0);
            }
            return true;
        }

        var bridge = tile >= Tile.PontTurquoise;
        var index = bridge ? tile - Tile.PontTurquoise : (tile - Tile.EchoTurquoiseEteint) % 3;
        var lit = bridge || tile >= Tile.EchoTurquoise;
        var tone = tones[index];
        for (var y = 0; y < 32; y++)
        for (var x = 0; x < 32; x++)
        {
            // Des facettes en losanges : clair au centre de chacune, arêtes franches.
            int u = (x + y) % 16, v = (x - y + 32) % 16;
            var edge = u == 0 || v == 0;
            var facet = ((x + y) / 16 + (x - y + 32) / 16) % 3;
            var power = (lit ? 0.92f : 0.45f) + facet * 0.09f + (8 - Math.Abs(u - 8)) * 0.012f;
            var rgb = edge ? Pelt.Mix(tone, 0xFFFFFF, lit ? 0.65f : 0.2f) : Tone(tone, power);
            if (bridge)
            {
                // Une dentelle de lumière : des fils pleins, et des jours entre eux.
                var thread = edge || u == 8 || v == 8 || x is 0 or 31 || y is 0 or 31;
                color.Set(x, y, thread ? Pelt.Mix(tone, 0xFFFFFF, 0.6f) : rgb, thread || (x + y) % 2 == 0 ? 255 : 0);
                if (thread) glow.Set(x, y, tone);
                continue;
            }
            color.Set(x, y, rgb);
            if (lit) glow.Set(x, y, Tone(tone, edge ? 0.9f : 0.55f));
        }
        return true;
    }
}
