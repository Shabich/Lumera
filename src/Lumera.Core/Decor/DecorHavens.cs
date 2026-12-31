namespace Lumera.Core;

public enum HavenKind { Cenote, GrandeArche, CercleChantant }

/// <summary>
/// Trois sortes de lieux rares, dans les mondes récents : la cénote des lucioles (un gouffre aux parois
/// verdoyantes et aux cascades), la grande arche du ciel (une arche de roche colossale d'où tombe une chute)
/// et le cercle chantant des veilleurs (des pierres dressées dont les bourgeons chantent).
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int HavenCell = 768, HavenReach = 42, CenoteRadius = 22;

    public readonly record struct Haven(HavenKind Kind, int X, int Ground, int Z, uint Seed);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), Haven?> _havens = new();

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), Haven?> _havenSites = new();

    private static int HavenIndex(int a) => (int)Math.Floor(a / (double)HavenCell);

    /// <summary>Le lieu rare de cette grande case de 768×768, ou null.</summary>
    public Haven? HavenIn(int cx, int cz)
    {
        // Pendant qu'on cherche un sanctuaire, on ne peut pas lui demander où il est.
        if (_searching > 0) return HavenSite(cx, cz);
        return _havens.TryGetValue((cx, cz), out var known) ? known
            : _havens.GetOrAdd((cx, cz), HavenSite(cx, cz) is { } site && !OnShrine(site) ? site : null);
    }

    /// <summary>
    /// L'emplacement envisagé, sans regarder les sanctuaires : c'est lui que les villages et les ruines évitent
    /// (les sanctuaires regardent les villages : se consulter l'un l'autre tournerait en rond).
    /// </summary>
    private Haven? HavenSite(int cx, int cz) =>
        !HasDecor || !Options.Structures ? null
        : _havenSites.TryGetValue((cx, cz), out var known) ? known : _havenSites.GetOrAdd((cx, cz), SearchHaven(cx, cz));

    private bool NearHavenSite(int x, int z, int margin) =>
        HavenSite(HavenIndex(x), HavenIndex(z)) is { } p &&
        Math.Abs(x - p.X) < HavenReach + margin && Math.Abs(z - p.Z) < HavenReach + margin;

    private bool NearHaven(int x, int z, int margin) =>
        HavenIn(HavenIndex(x), HavenIndex(z)) is { } p &&
        Math.Abs(x - p.X) < HavenReach + margin && Math.Abs(z - p.Z) < HavenReach + margin;

    private bool OnShrine(Haven p)
    {
        foreach (var plan in Plans)
        {
            if (!plan.OnLand) continue;
            for (var oz = -96; oz <= 96; oz += 96)
            for (var ox = -96; ox <= 96; ox += 96)
                if (ShrineIn(ShrineIndex(p.X + ox), ShrineIndex(p.Z + oz), plan.God) is { } s &&
                    (plan.Zone.Covers(p.X + ox - s.X, p.Z + oz - s.Z, 8) || plan.View(p.X + ox - s.X, p.Z + oz - s.Z, 0)))
                    return true;
        }
        return false;
    }

    private Haven? SearchHaven(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 370, cx, 0, cz);
        if (r % 100 >= 70) return null;
        for (var i = 0; i < 24; i++)
        {
            var h = Noise.Hash(Seed + 371, cx, i, cz);
            var x = cx * HavenCell + 80 + (int)(h % (HavenCell - 160));
            var z = cz * HavenCell + 80 + (int)((h >> 20) % (HavenCell - 160));
            var ground = NaturalHeight(x, z);
            if (ground is <= 196 or >= 232 || Math.Abs(x) + Math.Abs(z) < 260) continue;
            var fits = true;
            for (var dz = -32; dz <= 32 && fits; dz += 16)
            for (var dx = -32; dx <= 32 && fits; dx += 16)
            {
                int px = x + dx, pz = z + dz, n = NaturalHeight(px, pz);
                fits = Math.Abs(n - ground) <= 9 && n > WorldConst.SeaLevel + 1 && Canyon(px, pz) < 0.05 && Mist(px, pz) < 0.05 && Lake(px, pz) < 0.05;
            }
            if (!fits) continue;
            if (Math.Abs(x - WorldTree.X) < 180 && Math.Abs(z - WorldTree.Z) < 180) continue;
            static int Rare(int a) => (int)Math.Floor(a / (double)RareCell);
            if (RareIn(Rare(x), Rare(z)) is { } rare && Math.Abs(x - rare.X) < 140 && Math.Abs(z - rare.Z) < 140) continue;
            var kind = (HavenKind)((r >> 16) % 3);
            // La jungle n'accueille que les cénotes.
            if (IsJungle(x, z, ground)) kind = HavenKind.Cenote;
            return new(kind, x, ground, z, (uint)(h >> 32));
        }
        return null;
    }

    /// <summary>
    /// Le gouffre de la cénote : un bourrelet de roche qui se relève autour, des parois à pic jusqu'à l'eau,
    /// une étroite grève et un îlot au milieu.
    /// </summary>
    private int HavenLand(int x, int z, int height)
    {
        if (HavenIn(HavenIndex(x), HavenIndex(z)) is not { Kind: HavenKind.Cenote } p) return height;
        long dx = x - p.X, dz = z - p.Z, d2 = dx * dx + dz * dz;
        if (d2 >= HavenReach * HavenReach) return height;
        var ragged = (Noise.Value2(Seed + 372, x, z, 9) - 32768) / 9000.0 + (Noise.Value2(Seed + 373, x, z, 3) - 32768) / 40000.0;
        var far = Math.Sqrt(d2) + ragged;
        if (far > CenoteRadius)
        {
            // La lèvre : haute au bord, elle redescend en douceur vers le paysage.
            var rise = Math.Clamp((HavenReach - 2 - far) / (HavenReach - 2 - CenoteRadius - 3), 0, 1);
            var lip = 11 + (Noise.Value2(Seed + 378, x, z, 13) - 32768) / 7000;
            return height + (int)(rise * rise * lip);
        }
        const int Bed = WorldConst.SeaLevel - 7;
        // Au centre, un îlot.
        if (far < 5) return WorldConst.SeaLevel + (far < 3 ? 2 : 0);
        if (far < CenoteRadius - 4) return Bed;
        return far < CenoteRadius - 2 ? WorldConst.SeaLevel + 1 : WorldConst.SeaLevel + 3;
    }

    private void PlaceHavens(Chunk chunk, int ox, int oz)
    {
        // Un lieu est à plus de 80 blocs du bord de sa case : seule la case du chunk compte.
        if (HavenIn(HavenIndex(ox), HavenIndex(oz)) is not { } p ||
            p.X + HavenReach < ox || p.X - HavenReach > ox + 15 || p.Z + HavenReach < oz || p.Z - HavenReach > oz + 15) return;
        switch (p.Kind)
        {
            case HavenKind.Cenote: Cenote(chunk, ox, oz, p); break;
            case HavenKind.GrandeArche: SkyArch(chunk, ox, oz, p); break;
            default:
                if (HasFinish) GreatRing(chunk, ox, oz, p);
                else SingingRing(chunk, ox, oz, p);
                break;
        }
    }

    private void Cenote(Chunk chunk, int ox, int oz, Haven p)
    {
        const int Water = WorldConst.SeaLevel;
        // Quatre cascades depuis le bord.
        for (var i = 0; i < 4; i++)
        {
            var (cx, cz) = Compass[(i * 4 + (int)(p.Seed % 4)) % 16];
            for (var far = CenoteRadius + 6; far > 6; far--)
            {
                int wx = p.X + cx * far / 100, wz = p.Z + cz * far / 100;
                var h = HeightAt(wx, wz);
                if (h > WorldConst.SeaLevel + 4) continue;
                // La première colonne sous le bord reçoit l'eau.
                var lip = HeightAt(p.X + cx * (far + 2) / 100, p.Z + cz * (far + 2) / 100);
                for (var side = 0; side < 2; side++)
                {
                    int sx = wx - (Math.Abs(cz) > Math.Abs(cx) ? side : 0), sz = wz - (Math.Abs(cz) > Math.Abs(cx) ? 0 : side);
                    for (var y = HeightAt(sx, sz) + 1; y <= lip - 1; y++) Put(chunk, sx - ox, y, sz - oz, Block.Eau);
                }
                break;
            }
        }
        // Les rideaux de lianes et les lanternes sur les parois.
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z;
            long dx = wx - p.X, dz = wz - p.Z, d2 = dx * dx + dz * dz;
            if (d2 > (CenoteRadius + 1) * (CenoteRadius + 1)) continue;
            var h = HeightAt(wx, wz);
            var high = Math.Max(Math.Max(HeightAt(wx + 1, wz), HeightAt(wx - 1, wz)), Math.Max(HeightAt(wx, wz + 1), HeightAt(wx, wz - 1)));
            var r = Noise.Hash(Seed + 374, wx, 0, wz);
            if (high - h >= 4 && r % 100 < 55)
            {
                var length = 3 + (int)((r >> 8) % (uint)Math.Max(1, high - h - 3));
                for (var k = 0; k < length && high - 1 - k > Water; k++) Hang(chunk, x, high - 1 - k, z, Block.Liane);
                if ((r >> 16) % 7 == 0) Hang(chunk, x, Math.Max(Water + 2, high - 1 - length), z, Block.LanternePendante);
            }
            // Le fond de l'eau brille.
            if (h < Water && d2 > 36 && (r >> 24) % 100 < 6) chunk.Set(x, h, z, Block.Lueur);
            else if (h < Water && (r >> 24) % 100 < 16) chunk.Set(x, h, z, Block.CristalAzur);
            else if (h < Water - 1 && (r >> 32) % 100 < 7) chunk.Set(x, Water + 1, z, Block.Nenuphar);
            else if (h == Water + 1 && chunk.Get(x, h + 1, z) == Block.Air && (r >> 40) % 100 < 14) chunk.Set(x, h + 1, z, Block.ChampignonPhare);
        }
        // Sur l'îlot, un grand arbre ancien ; des bosquets sur la couronne.
        new TreeBuilder(chunk, ox, oz, new TreeSpot(TreeKind.Ancien, p.X, Water + 2, p.Z, 28, p.Seed)).Build();
        for (var i = 0; i < 18; i++)
        {
            var r = Noise.Hash(Seed + 375, p.X, i, p.Z);
            var (cx, cz) = Compass[r % 16];
            var far = CenoteRadius + 3 + (int)((r >> 4) % 13);
            int wx = p.X + cx * far / 100, wz = p.Z + cz * far / 100;
            new TreeBuilder(chunk, ox, oz, new TreeSpot((r >> 16) % 3 == 0 ? TreeKind.Fleuri : TreeKind.Palmier,
                wx, HeightAt(wx, wz), wz, 6 + (int)((r >> 20) % 6), Noise.Hash(Seed + 376, wx, i, wz))).Build();
        }
    }

    private void SkyArch(Chunk chunk, int ox, int oz, Haven p)
    {
        // Une arche plus haute que large : elle doit dépasser des forêts.
        const int Radius = 32, High = Radius * 3 / 2;
        var alongX = p.Seed % 2 == 0;
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z;
            int along = alongX ? wx - p.X : wz - p.Z, side = alongX ? wz - p.Z : wx - p.X;
            if (Math.Abs(along) > Radius + 8 || Math.Abs(side) > 9) continue;
            var h = Noise.Hash(Seed + 377, wx, 0, wz);
            var foot = HeightAt(wx, wz);
            var lowest = int.MaxValue;
            var highest = int.MinValue;
            for (var y = foot - 3; y <= p.Ground + High + 10; y++)
            {
                var up = y - p.Ground;
                var flat = Math.Max(up, 0) * Radius / (double)High;
                var d = Math.Sqrt((double)along * along + flat * flat);
                // Plus épaisse et plus large aux pieds qu'au sommet.
                var low = Math.Clamp(1 - up / (double)High, 0, 1);
                var thick = 4.0 + 3.5 * low * low + (Noise.Value3(Seed + 378, wx, y, wz, 5) - 32768) / 14000.0;
                if (Math.Abs(d - (Radius - 3)) > thick) continue;
                if (Math.Abs(side) > 3 + 4 * low * low + (Noise.Value3(Seed + 379, wx, y, wz, 7) - 32768) / 16000.0) continue;
                var block = CliffStone(Land.Prairie, y, along / 5);
                if (Noise.Value3(Seed + 380, wx, y / 4, wz, 5) > 40000) block = Block.Feuillage;
                else if ((h + (ulong)y * 2654435761u) % 173 == 0) block = Block.CristalAzur;
                chunk.Set(x, y, z, block);
                lowest = Math.Min(lowest, y);
                highest = Math.Max(highest, y);
            }
            if (highest == int.MinValue) continue;
            // Le dessus : mousse, fleurs ; le dessous : lianes et racines.
            if (highest > p.Ground + 6)
            {
                chunk.Set(x, highest, z, Block.Mousse);
                var green = (h >> 8) % 100;
                if (green < 18) chunk.Set(x, highest + 1, z, Block.HerbeHaute);
                else if (green < 28) chunk.Set(x, highest + 1, z, Block.FleurEtoile);
                else if (green < 34) Crown(chunk, x, highest + 2, z, 2, Block.FeuillageClair);
                if (lowest > foot + 4 && (h >> 16) % 100 < 28)
                    for (var k = 1; k <= 2 + (int)((h >> 24) % 14) && lowest - k > foot + 2; k++)
                        Hang(chunk, x, lowest - k, z, (h >> 32) % 3 == 0 ? Block.Racines : Block.Liane);
            }
        }

        // La chute, depuis la clé de voûte, et le bassin qui la reçoit.
        for (var dz = -6; dz <= 6; dz++)
        for (var dx = -6; dx <= 6; dx++)
        {
            int wx = p.X + dx, wz = p.Z + dz, x = wx - ox, z = wz - oz;
            if ((uint)x >= 16 || (uint)z >= 16) continue;
            var d = dx * dx + dz * dz;
            var h = HeightAt(wx, wz);
            if (d <= 20)
            {
                for (var y = p.Ground + 1; y <= h + 1; y++) chunk.Set(x, y, z, Block.Air);
                chunk.Set(x, p.Ground, z, Block.Eau);
                chunk.Set(x, p.Ground - 1, z, d <= 9 ? Block.Eau : Block.PierreMoussue);
                chunk.Set(x, p.Ground - 2, z, d % 7 == 0 ? Block.Lueur : Block.PierreMoussue);
                for (var y = h + 1; y < p.Ground - 1; y++) chunk.Set(x, y, z, Block.PierreMoussue);
            }
            else if (d <= 34)
            {
                for (var y = h; y <= p.Ground; y++) chunk.Set(x, y, z, Block.PierreMoussue);
                if (h <= p.Ground && chunk.Get(x, p.Ground + 1, z) == Block.Air && d % 3 == 0) chunk.Set(x, p.Ground + 1, z, Block.Roseau);
            }
            if (d > 1) continue;
            for (var y = p.Ground + 1; y < p.Ground + High - 14; y++) if (chunk.Get(x, y, z) == Block.Air) chunk.Set(x, y, z, Block.Eau);
        }
    }

    private void SingingRing(Chunk chunk, int ox, int oz, Haven p)
    {
        const int Radius = 11;
        var g = p.Ground;
        // Le parvis : un sol plat de pierre de lune, en anneaux.
        for (var dz = -Radius - 5; dz <= Radius + 5; dz++)
        for (var dx = -Radius - 5; dx <= Radius + 5; dx++)
        {
            int wx = p.X + dx, wz = p.Z + dz, x = wx - ox, z = wz - oz;
            if ((uint)x >= 16 || (uint)z >= 16) continue;
            var d = dx * dx + dz * dz;
            if (d > (Radius + 5) * (Radius + 5)) continue;
            var h = HeightAt(wx, wz);
            var r = Noise.Hash(Seed + 381, wx, 0, wz);
            // Au-delà du cercle, le pavage se perd dans l'herbe.
            if (d > (Radius + 2) * (Radius + 2) && r % 3 != 0) continue;
            for (var y = h + 1; y < g; y++) chunk.Set(x, y, z, RuinStone(wx, y, wz));
            for (var y = g + 1; y <= Math.Max(h, g) + 3; y++) chunk.Set(x, y, z, Block.Air);
            var ring = (int)Math.Sqrt(d);
            chunk.Set(x, g, z, ring is 3 or 8 ? Watcher("Mosaïque") : ring == 5 && r % 2 == 0 ? Block.Mousse : RuinStone(wx, g, wz, 30));
        }

        void Set(int dx, int y, int dz, Block b) => Put(chunk, p.X + dx - ox, y, p.Z + dz - oz, b);

        // Neuf pierres dressées, de hauteurs différentes, et devant chacune son bourgeon sur un socle.
        ReadOnlySpan<(int X, int Z)> ways = [(100, 0), (77, 64), (17, 98), (-50, 87), (-94, 34), (-94, -34), (-50, -87), (17, -98), (77, -64)];
        for (var i = 0; i < ways.Length; i++)
        {
            var (cx, cz) = ways[i];
            var r = Noise.Hash(Seed + 382, p.X, i, p.Z);
            int sx = cx * Radius / 100, sz = cz * Radius / 100;
            var tall = 5 + (int)(r % 5);
            var (wx, wz) = Math.Abs(cx) > Math.Abs(cz) ? (0, 1) : (1, 0);
            for (var y = g + 1; y <= g + tall; y++)
            {
                Set(sx, y, sz, y == g + tall - 1 ? Block.Glyphe : RuinStone(p.X + sx, y, p.Z + sz, 30));
                if (y < g + tall - 1) Set(sx + wx, y, sz + wz, RuinStone(p.X + sx + wx, y, p.Z + sz + wz, 40));
            }
            Set(sx, g + tall + 1, sz, i % 3 == 0 ? Block.CristalAzur : Block.Mousse);
            int bx = cx * (Radius - 3) / 100, bz = cz * (Radius - 3) / 100;
            Set(bx, g + 1, bz, Watcher("Pierre ciselée"));
            Set(bx, g + 2, bz, Resonance.Of(Echo.Bourgeon, i % 3));
        }
        // Au centre : ce qui répond aux chants.
        for (var color = 0; color < Resonance.Colors; color++)
        {
            var (cx, cz) = ways[color * 3 + 1];
            Set(cx * 4 / 100, g + 1, cz * 4 / 100, Resonance.Of(Echo.Clochette, color));
            var (vx, vz) = ways[color * 3 + 2];
            Set(vx * 4 / 100, g + 1, vz * 4 / 100, Resonance.Of(Echo.Corolle, color));
            Set(vx * 6 / 100, g + 1, vz * 6 / 100, Resonance.Of(Echo.Veilleuse, color));
        }
        for (var y = g + 1; y <= g + 2; y++) Set(0, y, 0, Watcher("Pierre gravée"));
        Set(0, g + 3, 0, Block.Lueur);
        // Des cristaux flottent au-dessus du cercle.
        for (var i = 0; i < 6; i++)
        {
            var (cx, cz) = ways[i * 3 % 9];
            var far = 3 + i % 3 * 2;
            for (var y = 0; y <= i % 2; y++) Set(cx * far / 100, g + 9 + i + y, cz * far / 100, Block.CristalAzur);
        }
    }
}
