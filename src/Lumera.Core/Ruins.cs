namespace Lumera.Core;

public enum RuinKind { Temple, Statue, CiteEngloutie, Observatoire }

/// <summary>
/// Les ruines des anciens veilleurs : un temple repris par la jungle, une tête de géant à moitié enterrée,
/// une cité engloutie, et des observatoires brisés sur les grandes îles. Calculées en nombres entiers.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int RuinCell = 128, RuinReach = 14;

    public readonly record struct Ruin(RuinKind Kind, int X, int Ground, int Z, uint Seed);

    /// <summary>La ruine au sol ou au fond de l'eau de cette grande case, ou null.</summary>
    public Ruin? RuinIn(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 90, cx, 0, cz);
        if (r % 100 >= 55) return null;
        var x = cx * RuinCell + 24 + (int)((r >> 7) % 80);
        var z = cz * RuinCell + 24 + (int)((r >> 17) % 80);
        var h = HeightAt(x, z);
        if (InVillage(x, z) || Lake(x, z) > 0.4) return null;
        if (h <= WorldConst.SeaLevel - 12) return new(RuinKind.CiteEngloutie, x, h, z, r);
        if (h <= WorldConst.SeaLevel + 2 || h > 235 || Canyon(x, z) > 0.4 || Mist(x, z) > 0.4) return null;
        // Pas de temple ni de tête de géant à cheval sur une pente.
        if (!Level(x, z, 10, 6)) return null;
        return new(IsJungle(x, z) ? RuinKind.Temple : RuinKind.Statue, x, h, z, r);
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


    private void Statue(Chunk chunk, int ox, int oz, Ruin r)
    {
        var h = r.Ground;
        void At(int dx, int y, int dz, Block b) => Put(chunk, r.X + dx - ox, y, r.Z + dz - oz, b);

        for (var dz = -5; dz <= 8; dz++)
        for (var dx = -7; dx <= 12; dx++)
        for (var y = h + 1; y <= h + 15; y++)
            At(dx, y, dz, Block.Air);
        // La tête, enfoncée jusqu'au menton : mâchoire étroite, sommet arrondi.
        for (var y = h - 2; y <= h + 12; y++)
        for (var dz = -4; dz <= 3; dz++)
        for (var dx = -5; dx <= 5; dx++)
        {
            var wide = y <= h + 1 ? 4 : y <= h + 9 ? 5 : y == h + 10 ? 4 : y == h + 11 ? 3 : 2;
            var deep = y <= h + 9 ? 3 : y <= h + 11 ? 2 : 1;
            if (Math.Abs(dx) > wide || dz > deep || dz < -deep - 1) continue;
            // Les arêtes verticales sont rognées.
            if (Math.Abs(dx) == wide && (dz == -deep - 1 || (dz == deep && y <= h + 1))) continue;
            var b = RuinStone(r.X + dx, y, r.Z + dz, y > h + 9 || dz < 0 ? 75 : 12);
            // Pas de glyphe au hasard sur le visage : ils sont réservés aux yeux et au front.
            if (b == Block.Glyphe && dz > 0) b = Watcher("Grandes dalles");
            At(dx, y, dz, y == h + 12 ? Block.Mousse : b);
        }
        // Le diadème, et son glyphe au front.
        for (var dx = -5; dx <= 5; dx++) At(dx, h + 9, 4, dx == 0 ? Block.Glyphe : Watcher("Pierre ciselée"));
        At(0, h + 10, 3, Block.Glyphe);
        foreach (var side in (int[])[-1, 1])
        {
            for (var dz = -3; dz <= 3; dz++) At(side * 6, h + 9, dz, Watcher("Pierre ciselée"));
            // Les oreilles et leurs pendants.
            for (var y = h + 3; y <= h + 6; y++) At(side * 6, y, 0, Watcher("Pierre ciselée"));
            At(side * 6, h + 2, 0, Block.Glyphe);
            // Les yeux, en creux sous l'arcade, luisent encore.
            for (var dx = 2; dx <= 3; dx++)
            {
                At(side * dx, h + 6, 3, Block.Air);
                At(side * dx, h + 6, 2, Block.Glyphe);
                At(side * dx, h + 7, 4, Watcher("Pierre ciselée"));
                At(side * dx, h + 5, 4, Watcher("Pierre ciselée"));
            }
        }
        // Le nez, la bouche close et le menton.
        for (var y = h + 4; y <= h + 7; y++) At(0, y, 4, Watcher("Pierre ciselée"));
        for (var dx = -1; dx <= 1; dx++)
        {
            At(dx, h + 3, 4, Watcher("Pierre ciselée"));
            At(dx, h, 4, Watcher("Briques moussues"));
        }
        At(0, h + 3, 5, Watcher("Pierre ciselée"));
        for (var dx = -2; dx <= 2; dx++)
        {
            At(dx, h + 1, 3, Block.Air);
            At(dx, h + 1, 2, Block.Ardoise);
            if (Math.Abs(dx) < 2) At(dx, h + 2, 4, Watcher("Pierre ciselée"));
        }
        // Des buissons sur le crâne.
        for (var i = 0; i < 10; i++)
        {
            var roll = Noise.Hash(Seed + 93, r.X, i, r.Z);
            At((int)(roll % 5) - 2, h + 13, (int)((roll >> 8) % 3) - 1, Block.Feuillage);
        }
        // La main qui sort de terre, et l'orbe qu'elle tient encore.
        for (var dz = 3; dz <= 7; dz++)
        for (var dx = 7; dx <= 11; dx++)
        {
            Foundation(chunk, ox, oz, r.X + dx, r.Z + dz, h);
            var rim = dx is 7 or 11 || dz is 3 or 7;
            if (!rim) continue;
            if ((dx + dz) % 2 != 0) continue;
            var tall = 3 + (int)(Noise.Hash(Seed + 94, r.X + dx, 0, r.Z + dz) % 3);
            for (var y = h + 1; y <= h + tall; y++) At(dx, y, dz, RuinStone(r.X + dx, y, r.Z + dz));
        }
        for (var y = h + 1; y <= h + 2; y++) At(9, y, 5, Watcher("Pierre ciselée"));
        foreach (var (dx, dy, dz) in ((int, int, int)[])[(0, 3, 0), (0, 4, 0), (0, 5, 0), (1, 4, 0), (-1, 4, 0), (0, 4, 1), (0, 4, -1)])
            At(9 + dx, h + dy, 5 + dz, Block.Glyphe);
    }

}
