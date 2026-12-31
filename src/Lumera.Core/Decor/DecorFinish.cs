namespace Lumera.Core;

/// <summary>
/// Les retouches des mondes les plus récents (relief 6) : le cercle chantant devient grand et coloré, et les fleurs
/// géantes ont des pétales séparés aux couleurs vives, pour se lire aussi vues du ciel.
/// </summary>
public sealed partial class TerrainGenerator
{
    /// <summary>Les couleurs d'enduit qui répondent aux trois chants : turquoise, violet, bleu.</summary>
    private static readonly int[] SongTints = [7, 10, 8];

    private const int Ink = 2, Moon = 0;

    private void GreatRing(Chunk chunk, int ox, int oz, Haven p)
    {
        const int Radius = 18, Buds = 11;
        var g = p.Ground;
        ReadOnlySpan<(int X, int Z)> ways = [(100, 0), (77, 64), (17, 98), (-50, 87), (-94, 34), (-94, -34), (-50, -87), (17, -98), (77, -64)];
        // Le parvis : pierre de nuit, anneaux de lune et neuf rayons aux couleurs des chants.
        for (var dz = -Radius - 6; dz <= Radius + 6; dz++)
        for (var dx = -Radius - 6; dx <= Radius + 6; dx++)
        {
            int wx = p.X + dx, wz = p.Z + dz, x = wx - ox, z = wz - oz;
            if ((uint)x >= 16 || (uint)z >= 16) continue;
            var d = Math.Sqrt(dx * dx + dz * dz);
            if (d > Radius + 6) continue;
            var h = HeightAt(wx, wz);
            var r = Noise.Hash(Seed + 381, wx, 0, wz);
            if (d > Radius + 3 && r % 3 != 0) continue;
            for (var y = h + 1; y < g; y++) chunk.Set(x, y, z, RuinStone(wx, y, wz));
            for (var y = g + 1; y <= Math.Max(h, g) + 4; y++) chunk.Set(x, y, z, Block.Air);
            var floor = Essentials.Plaster(Ink);
            if (d > Radius + 2) floor = RuinStone(wx, g, wz, 30);
            else if ((int)d is 6 or Radius + 1 or Radius + 2) floor = Essentials.Plaster(Moon);
            else if (d is > 6 and < Radius)
                for (var i = 0; i < ways.Length; i++)
                {
                    var (cx, cz) = ways[i];
                    // Devant ce rayon-là et à moins d'un bloc et demi de sa ligne.
                    if (dx * cx + dz * cz > 0 && Math.Abs(dx * cz - dz * cx) <= 130) floor = Essentials.Plaster(SongTints[i % 3]);
                }
            else if (d < 2.5) floor = Block.Lueur;
            chunk.Set(x, g, z, floor);
        }

        void Set(int dx, int y, int dz, Block b) => Put(chunk, p.X + dx - ox, y, p.Z + dz - oz, b);

        // Neuf grandes pierres sombres, larges de deux, coiffées de la couleur de leur chant.
        for (var i = 0; i < ways.Length; i++)
        {
            var (cx, cz) = ways[i];
            var tint = SongTints[i % 3];
            int sx = cx * Radius / 100, sz = cz * Radius / 100;
            var tall = 9 + (int)(Noise.Hash(Seed + 382, p.X, i, p.Z) % 5);
            for (var y = g + 1; y <= g + tall; y++)
            for (var w = 0; w < 4; w++)
            {
                // La pointe s'affine : une seule colonne sur les deux derniers blocs.
                if (w > 0 && y > g + tall - 2) continue;
                var block = y == g + tall - 3 || y == g + 3 ? Essentials.Plaster(tint) : Essentials.Plaster(Ink);
                Set(sx + (w & 1), y, sz + (w >> 1), block);
            }
            Set(sx, g + tall + 1, sz, Essentials.StainedGlass(tint));
            Set(sx, g + tall + 2, sz, Essentials.StainedGlass(tint));
            Set(sx, g + tall + 3, sz, Block.Lueur);
            int bx = cx * Buds / 100, bz = cz * Buds / 100;
            Set(bx, g + 1, bz, Essentials.Plaster(tint));
            Set(bx, g + 2, bz, Resonance.Of(Echo.Bourgeon, i % 3));
        }
        // Au centre : ce qui répond aux chants, autour d'une aiguille aux trois couleurs.
        for (var color = 0; color < Resonance.Colors; color++)
        {
            var (cx, cz) = ways[color * 3 + 1];
            Set(cx * 4 / 100, g + 1, cz * 4 / 100, Resonance.Of(Echo.Clochette, color));
            var (vx, vz) = ways[color * 3 + 2];
            Set(vx * 4 / 100, g + 1, vz * 4 / 100, Resonance.Of(Echo.Corolle, color));
            Set(vx * 6 / 100, g + 1, vz * 6 / 100, Resonance.Of(Echo.Veilleuse, color));
        }
        for (var y = g + 1; y <= g + 9; y++)
            Set(0, y, 0, y <= g + 3 ? Essentials.Plaster(Moon) : Essentials.StainedGlass(SongTints[(y - g - 4) / 2]));
        Set(0, g + 10, 0, Block.Lueur);
        // Une couronne de cristaux flotte au-dessus, couleur par couleur.
        for (var i = 0; i < ways.Length; i++)
        {
            var (cx, cz) = ways[i];
            for (var y = 0; y < 2; y++) Set(cx * 8 / 100, g + 14 + i % 3 + y, cz * 8 / 100, Essentials.StainedGlass(SongTints[i % 3]));
        }
    }

    /// <summary>Rose, rouge braise, violet, orange, blanc : des teintes que ni l'herbe ni les feuillages n'ont.</summary>
    private static readonly int[] BloomTints = [11, 3, 10, 4, 0];

    private const int Honey = 5;

    private void BrightBlooms(Chunk chunk, int ox, int oz, in Island island)
    {
        var count = 3 + island.Radius / 10;
        for (var i = 0; i < count; i++)
        {
            var r = Noise.Hash(Seed + 353, island.X, i, island.Z);
            var (cx, cz) = Compass[(i * 16 / count + (int)(r % 3)) % 16];
            var far = i == 0 ? 0 : island.Radius * (72 + (int)((r >> 4) % 16)) / 100;
            int bx = island.X + cx * far / 100, bz = island.Z + cz * far / 100;
            var tall = i == 0 ? 13 : 4 + (int)((r >> 16) % 6);
            var wide = i == 0 ? 7 : 4;
            var ground = IslandTopAt(island, bx, bz);
            if (!InIsland(island, bx, ground - 2, bz)) continue;
            for (var dz = -wide; dz <= wide; dz++)
            for (var dx = -wide; dx <= wide; dx++)
                if (dx * dx + dz * dz <= wide * wide) Clearing(chunk, ox, oz, island, bx + dx, bz + dz);
            void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
            var (lx, lz) = Compass[(r >> 32) % 16];
            int hx = bx, hz = bz;
            for (var y = 1; y <= tall; y++)
            {
                // La tige penche de deux blocs au plus : elle reste d'un seul tenant.
                hx = bx + lx * y * y / (tall * tall * 45);
                hz = bz + lz * y * y / (tall * tall * 45);
                Set(hx, ground + y, hz, Block.TroncVoute);
                if (y == tall / 2)
                    foreach (var way in (int[])[-1, 1])
                        for (var k = 1; k <= wide / 2 + 1; k++) Set(hx + way * k, ground + y + k / 2, hz, Block.FeuillageVoute);
            }
            var head = ground + tall + 1;
            // Des voisines n'ont jamais la même couleur.
            var tint = BloomTints[(int)((island.Seed >> 8) % 5 + (uint)i) % BloomTints.Length];
            var petal = Essentials.Wool(tint);
            var tip = Essentials.Wool(tint == Moon ? Honey : Moon);
            var vein = Essentials.Wool(tint == Moon ? Honey : tint == 11 ? 3 : 11);
            var turn = (r >> 40) % 60 * Math.PI / 180;
            for (var dz = -wide; dz <= wide; dz++)
            for (var dx = -wide; dx <= wide; dx++)
            {
                var d = Math.Sqrt(dx * dx + dz * dz);
                var y = head + (int)(d * d / (wide * 2.2));
                if (d < wide * 0.3)
                {
                    // Le cœur jaune, bombé.
                    Set(hx + dx, y, hz + dz, Essentials.Wool(Honey));
                    Set(hx + dx, y + 1, hz + dz, d < 1.2 ? Block.Lueur : Essentials.Wool(Honey));
                    continue;
                }
                // Six pétales séparés : l'écart à l'axe du plus proche, mesuré en blocs.
                const double Sixth = Math.PI / 3;
                var angle = Math.Atan2(dz, dx) - turn;
                var off = Math.Abs(angle - Math.Round(angle / Sixth) * Sixth);
                var across = Math.Sin(off) * d;
                var half = 0.4 + wide * 0.19 * Math.Sin(Math.PI * Math.Min(d / (wide + 0.6), 1));
                if (d > wide + 0.4 || across > half) continue;
                Set(hx + dx, y, hz + dz, d > wide - 1.4 ? tip : across < 0.55 ? vein : petal);
                if (d < wide * 0.55) Set(hx + dx, y - 1, hz + dz, Block.FeuillageVoute);
            }
            Set(hx, head + 2, hz, Block.Lueur);
        }
    }
}
