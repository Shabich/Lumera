namespace Lumera.Core;

public enum RareKind { ArbreMonde, Cimetiere, GolemMontagne }

/// <summary>
/// Les lieux rares : l'arbre-monde (unique), les cimetières de baleines célestes et les golems-montagnes
/// endormis, qu'on escalade et dont on peut rejoindre le cœur. Tout en nombres entiers.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int RareCell = 1024, RareReach = 64, WorldTreeReach = 110;

    public sealed record RarePlace(RareKind Kind, int X, int Ground, int Z);

    private RarePlace? _worldTree;

    /// <summary>Il n'y en a qu'un par monde, à environ 900 blocs de l'origine.</summary>
    public RarePlace WorldTree
    {
        get
        {
            if (_worldTree is { } known) return known;
            var first = (int)(Noise.Hash(Seed + 100, 0, 0, 0) % 16);
            // Il lui faut une vraie colline verte : on tourne autour de l'origine jusqu'à la trouver.
            for (var far = 900; far <= 4000; far += 64)
            for (var turn = 0; turn < 16; turn++)
            {
                var (cx, cz) = Compass[(first + turn) % 16];
                int x = cx * far / 100, z = cz * far / 100, h = NaturalHeight(x, z);
                // Le calcul donne toujours le même résultat : deux fils peuvent le refaire sans danger.
                if (h is > 196 and < 245 && Meadow(x, z, h)) return _worldTree = new(RareKind.ArbreMonde, x, h, z);
            }
            return _worldTree = new(RareKind.ArbreMonde, 900, NaturalHeight(900, 0), 0);
        }
    }

    /// <summary>De la prairie tout autour : ni canyon, ni brume, ni lac, ni jungle, ni ravin.</summary>
    private bool Meadow(int x, int z, int height)
    {
        for (var dz = -80; dz <= 80; dz += 40)
        for (var dx = -80; dx <= 80; dx += 40)
        {
            int px = x + dx, pz = z + dz, h = NaturalHeight(px, pz);
            if (h < height - 20 || h > height + 14 || h <= WorldConst.SeaLevel + 1 ||
                Canyon(px, pz) > 0.05 || Mist(px, pz) > 0.05 || Lake(px, pz) > 0.05 || IsJungle(px, pz, h)) return false;
        }
        return true;
    }

    /// <summary>Le cimetière ou le golem de cette case de 1024×1024, ou null.</summary>
    public RarePlace? RareIn(int rx, int rz) =>
        _rare.TryGetValue((rx, rz), out var known) ? known : _rare.GetOrAdd((rx, rz), SearchRare(rx, rz));

    /// <summary>Vrai à moins de <paramref name="margin"/> blocs du terrain d'un cimetière ou d'un golem.</summary>
    private bool NearRare(int x, int z, int margin)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)RareCell);
        if (RareIn(Cell(x), Cell(z)) is not { } p) return false;
        var reach = (p.Kind == RareKind.Cimetiere ? 56 : 40) + margin;
        return Math.Abs(x - p.X) < reach && Math.Abs(z - p.Z) < reach;
    }

    /// <summary>
    /// Le sol d'un lieu rare : plat sous le monument, puis raccordé en douceur au paysage. Sans cela
    /// les os et les poings flotteraient d'un côté et s'enfonceraient de l'autre.
    /// </summary>
    private int RareLand(int x, int z, int height)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)RareCell);
        if (RareIn(Cell(x), Cell(z)) is not { } p) return height;
        var (flat, edge) = p.Kind == RareKind.Cimetiere ? (62, 86) : (45, 70);
        long dx = x - p.X, dz = z - p.Z, d2 = dx * dx + dz * dz;
        if (d2 >= (edge + 5) * (edge + 5)) return height;
        // Un bord irrégulier : la clairière ne doit pas se voir comme un cercle tracé au compas.
        var far = (int)Math.Sqrt(d2) + (Noise.Value2(Seed + 110, x, z, 17) - 32768) * 6 / 32768;
        if (far >= edge) return height;
        // Une pente en S, sans cassure en haut ni en bas.
        var t = Math.Max(0, far - flat) * 256 / (edge - flat);
        var blend = t * t * (768 - 2 * t) / 65536;
        var shaped = p.Ground + (height - p.Ground) * blend / 256;
        if (shaped == height) return height;
        // La zone d'un sanctuaire voisin n'est pas touchée : l'aplanissement s'efface en l'approchant.
        foreach (var plan in Plans)
        {
            if (!plan.ShapesLand) continue;
            // La zone peut appartenir à la région d'à côté : on regarde aussi plus loin.
            for (var oz = -160; oz <= 160; oz += 160)
            for (var ox = -160; ox <= 160; ox += 160)
                if (ShrineIn(ShrineIndex(x + ox), ShrineIndex(z + oz), plan.God) is { } s)
                    for (var margin = 0; margin < 16; margin += 2)
                        if (plan.Zone.Covers(x - s.X, z - s.Z, margin))
                            return height + (shaped - height) * margin / 16;
        }
        return shaped;
    }

    private RarePlace? SearchRare(int rx, int rz)
    {
        if (!Options.Structures) return null;
        var r = Noise.Hash(Seed + 101, rx, 0, rz);
        var kind = r % 2 == 0 ? RareKind.Cimetiere : RareKind.GolemMontagne;
        // Plusieurs essais dans la case : il faut un terrain sec et pas trop haut.
        for (var i = 0; i < 8; i++)
        {
            var h = Noise.Hash(Seed + 102, rx, i, rz);
            var x = rx * RareCell + 96 + (int)(h % (RareCell - 192));
            var z = rz * RareCell + 96 + (int)((h >> 20) % (RareCell - 192));
            var ground = NaturalHeight(x, z);
            if (ground is <= 196 or >= 240 || Canyon(x, z) > 0.3 || Mist(x, z) > 0.3 ||
                IsJungle(x, z, ground) || IsJungle(x + 40, z, NaturalHeight(x + 40, z)) || IsJungle(x - 40, z, NaturalHeight(x - 40, z))) continue;
            if (Math.Abs(x - WorldTree.X) < 200 && Math.Abs(z - WorldTree.Z) < 200) continue;
            return new(kind, x, ground, z);
        }
        return null;
    }

    private void PlaceRarePlaces(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)RareCell);
        bool Touches(RarePlace p)
        {
            var reach = p.Kind == RareKind.ArbreMonde ? WorldTreeReach : RareReach;
            return p.X + reach >= ox && p.X - reach <= ox + 15 && p.Z + reach >= oz && p.Z - reach <= oz + 15;
        }

        if (Touches(WorldTree)) BuildWorldTree(chunk, ox, oz, WorldTree);
        if (RareIn(Cell(ox), Cell(oz)) is { } place && Touches(place))
        {
            if (place.Kind == RareKind.Cimetiere) WhaleGraveyard(chunk, ox, oz, place);
            else SleepingGolem(chunk, ox, oz, place);
        }
    }

    /// <summary>Remplit un ellipsoïde ; le choix du bloc peut dépendre de la case (null : on ne touche pas).</summary>
    private static void Ellipsoid(Chunk chunk, int ox, int oz, int cx, int cy, int cz, int rx, int ry, int rz, Func<int, int, int, Block?> block)
    {
        long a = (long)rx * rx, b = (long)ry * ry, c = (long)rz * rz;
        for (var z = Math.Max(0, cz - rz - oz); z <= Math.Min(15, cz + rz - oz); z++)
        for (var x = Math.Max(0, cx - rx - ox); x <= Math.Min(15, cx + rx - ox); x++)
        for (var y = Math.Max(1, cy - ry); y <= Math.Min(WorldConst.Height - 1, cy + ry); y++)
        {
            long dx = x + ox - cx, dy = y - cy, dz = z + oz - cz;
            if (dx * dx * b * c + dy * dy * a * c + dz * dz * a * b > a * b * c) continue;
            if (block(x + ox, y, z + oz) is { } chosen) chunk.Set(x, y, z, chosen);
        }
    }
}
