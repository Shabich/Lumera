namespace Lumera.Core;

public enum RuinKind { Temple, Statue, CiteEngloutie, Observatoire }

/// <summary>
/// Les ruines des anciens veilleurs : un temple repris par la jungle, le colosse d'un veilleur endormi,
/// une cité engloutie, et des observatoires brisés sur les grandes îles. Calculées en nombres entiers.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int RuinCell = 128, RuinReach = 18;

    public readonly record struct Ruin(RuinKind Kind, int X, int Ground, int Z, uint Seed);

    /// <summary>La ruine au sol ou au fond de l'eau de cette grande case, ou null.</summary>
    public Ruin? RuinIn(int cx, int cz)
    {
        if (!Options.Structures) return null;
        var r = Noise.Hash(Seed + 90, cx, 0, cz);
        if (r % 100 >= 55) return null;
        var x = cx * RuinCell + 24 + (int)((r >> 7) % 80);
        var z = cz * RuinCell + 24 + (int)((r >> 17) % 80);
        var h = HeightAt(x, z);
        if (InVillage(x, z) || NearShrine(x, z, 40) || ShrineView(x, z, 30) || Lake(x, z) > 0.4 || NearRare(x, z, 24)) return null;
        if (h <= WorldConst.SeaLevel - 12) return NearStation(x, z, 40) || NearGallery(x, z, 26) ? null : new(RuinKind.CiteEngloutie, x, h, z, r);
        if (h <= WorldConst.SeaLevel + 2 || h > 235 || Canyon(x, z) > 0.4 || Mist(x, z) > 0.4) return null;
        // Pas de temple ni de tête de géant à cheval sur une pente.
        if (!Level(x, z, 10, 6)) return null;
        if (IsJungle(x, z)) return new(RuinKind.Temple, x, h, z, r);
        // Le colosse est un lieu rare : environ une case sur huit, au lieu d'une sur deux.
        return (r >> 3) % 100 < 22 ? new(RuinKind.Statue, x, h, z, r) : null;
    }

    /// <summary>L'observatoire d'une grande île, ou null.</summary>
    public Ruin? ObservatoryOn(in Island island) =>
        island.Radius >= 18 && island.Seed % 5 < 2 && !HasSkyVillage(island)
            ? new(RuinKind.Observatoire, island.X, island.Top + 4, island.Z, island.Seed)
            : null;

    private void PlaceRuins(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);
        for (var cz = Cell(oz - RuinReach, RuinCell); cz <= Cell(oz + 15 + RuinReach, RuinCell); cz++)
        for (var cx = Cell(ox - RuinReach, RuinCell); cx <= Cell(ox + 15 + RuinReach, RuinCell); cx++)
            if (RuinIn(cx, cz) is { } ruin && Touches(ruin, ox, oz))
                switch (ruin.Kind)
                {
                    case RuinKind.Temple: Temple(chunk, ox, oz, ruin); break;
                    case RuinKind.Statue: Statue(chunk, ox, oz, ruin); break;
                    default: SunkenCity(chunk, ox, oz, ruin); break;
                }

        for (var cz = Cell(oz - RuinReach, IslandCell) - 1; cz <= Cell(oz + 15 + RuinReach, IslandCell) + 1; cz++)
        for (var cx = Cell(ox - RuinReach, IslandCell) - 1; cx <= Cell(ox + 15 + RuinReach, IslandCell) + 1; cx++)
            if (IslandIn(cx, cz) is { } island && ObservatoryOn(island) is { } ruin && Touches(ruin, ox, oz))
                Observatory(chunk, ox, oz, ruin, island);

        static bool Touches(Ruin r, int ox, int oz) =>
            r.X + RuinReach >= ox && r.X - RuinReach <= ox + 15 && r.Z + RuinReach >= oz && r.Z - RuinReach <= oz + 15;
    }

    /// <summary>La famille « veilleurs » du catalogue.</summary>
    private const int WatcherKit = 9;

    private static Block Watcher(string piece, int way = 0)
    {
        var (first, facings) = Kit.Find(WatcherKit, piece);
        return (Block)((int)first + (facings > way ? way : 0));
    }

    /// <summary>Une pierre de ruine : briques de lune usées, moussues ou fissurées, avec de rares glyphes.</summary>
    private Block RuinStone(int x, int y, int z, int moss = 45)
    {
        var h = (int)(Noise.Hash(Seed + 91, x, y, z) % 100);
        if (h < 2) return Block.Glyphe;
        if (h < 2 + moss) return Watcher("Briques moussues");
        return (h % 5) switch
        {
            0 => Watcher("Briques fissurées"),
            1 => Watcher("Grandes dalles"),
            _ => Watcher("Briques"),
        };
    }

    /// <summary>Comble sous la ruine jusqu'au terrain, pour qu'elle ne flotte pas dans les pentes.</summary>
    private void Foundation(Chunk chunk, int ox, int oz, int wx, int wz, int top)
    {
        var bottom = Math.Max(1, Math.Min(HeightAt(wx, wz), top) - 1);
        for (var y = bottom; y <= top; y++) Put(chunk, wx - ox, y, wz - oz, RuinStone(wx, y, wz, 70));
    }
}
