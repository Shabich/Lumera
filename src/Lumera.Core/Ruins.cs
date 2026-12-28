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

    /// <summary>Une pierre de ruine : surtout moussue vers le bas, avec quelques glyphes.</summary>
    private Block RuinStone(int x, int y, int z, int moss = 45)
    {
        var h = Noise.Hash(Seed + 91, x, y, z) % 100;
        return h < 2 ? Block.Glyphe : h < 2 + moss ? Block.PierreMoussue : Block.PierreSculptee;
    }

    /// <summary>Comble sous la ruine jusqu'au terrain, pour qu'elle ne flotte pas dans les pentes.</summary>
    private void Foundation(Chunk chunk, int ox, int oz, int wx, int wz, int top)
    {
        var bottom = Math.Max(1, Math.Min(HeightAt(wx, wz), top) - 1);
        for (var y = bottom; y <= top; y++) Put(chunk, wx - ox, y, wz - oz, RuinStone(wx, y, wz, 70));
    }

    private void Temple(Chunk chunk, int ox, int oz, Ruin r)
    {
        var h = r.Ground;
        void At(int dx, int y, int dz, Block b) => Put(chunk, r.X + dx - ox, y, r.Z + dz - oz, b);

        for (var dz = -10; dz <= 12; dz++)
        for (var dx = -10; dx <= 10; dx++)
        for (var y = h + 1; y <= h + 18; y++)
            At(dx, y, dz, Block.Air);
        // Quatre gradins.
        for (var dz = -9; dz <= 9; dz++)
        for (var dx = -9; dx <= 9; dx++)
        {
            var ring = Math.Max(Math.Abs(dx), Math.Abs(dz));
            var top = h + 2 * Math.Min(4, (11 - ring) / 2);
            if (ring > 9) continue;
            Foundation(chunk, ox, oz, r.X + dx, r.Z + dz, h);
            for (var y = h + 1; y <= top; y++) At(dx, y, dz, RuinStone(r.X + dx, y, r.Z + dz));
            // Des lianes pendent du bord des gradins.
            if (ring is 9 or 7 or 5 && Noise.Hash(Seed + 92, r.X + dx, 0, r.Z + dz) % 5 == 0)
            {
                int ex = Math.Abs(dx) == ring ? dx + Math.Sign(dx) : dx, ez = Math.Abs(dx) == ring ? dz : dz + Math.Sign(dz);
                if (ez <= 0 || Math.Abs(ex) > 1)
                    for (var k = 0; k < 2; k++) At(ex, top - k, ez, Block.Liane);
            }
        }
        // L'escalier du sud.
        for (var k = 1; k <= 8; k++)
        for (var dx = -1; dx <= 1; dx++)
        {
            Foundation(chunk, ox, oz, r.X + dx, r.Z + 12 - k, h);
            for (var y = h + 1; y <= h + 9; y++) At(dx, y, 12 - k, y <= h + k ? RuinStone(r.X + dx, y, r.Z + 12 - k, 20) : Block.Air);
        }
        // Le sanctuaire : quatre piliers, un toit à deux étages, l'autel au cristal.
        foreach (var dx in (int[])[-3, 3])
        foreach (var dz in (int[])[-3, 3])
            for (var y = h + 9; y <= h + 12; y++)
                At(dx, y, dz, y == h + 11 ? Block.Glyphe : Block.PierreSculptee);
        for (var dz = -4; dz <= 4; dz++)
        for (var dx = -4; dx <= 4; dx++)
        {
            At(dx, h + 13, dz, RuinStone(r.X + dx, h + 13, r.Z + dz));
            if (Math.Max(Math.Abs(dx), Math.Abs(dz)) <= 2) At(dx, h + 14, dz, RuinStone(r.X + dx, h + 14, r.Z + dz));
        }
        At(0, h + 15, 0, Block.Glyphe);
        At(0, h + 9, 0, Block.Glyphe);
        At(0, h + 10, 0, Block.Cristal);
        foreach (var dx in (int[])[-3, 3])
        {
            At(dx, h + 1, 11, Block.PierreSculptee);
            At(dx, h + 2, 11, Block.Lanterne);
        }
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
            if (b == Block.Glyphe && dz > 0) b = Block.PierreSculptee;
            At(dx, y, dz, y == h + 12 ? Block.Mousse : b);
        }
        // Le diadème, et son glyphe au front.
        for (var dx = -5; dx <= 5; dx++) At(dx, h + 9, 4, dx == 0 ? Block.Glyphe : Block.PierreSculptee);
        At(0, h + 10, 3, Block.Glyphe);
        foreach (var side in (int[])[-1, 1])
        {
            for (var dz = -3; dz <= 3; dz++) At(side * 6, h + 9, dz, Block.PierreSculptee);
            // Les oreilles et leurs pendants.
            for (var y = h + 3; y <= h + 6; y++) At(side * 6, y, 0, Block.PierreSculptee);
            At(side * 6, h + 2, 0, Block.Glyphe);
            // Les yeux, en creux sous l'arcade, luisent encore.
            for (var dx = 2; dx <= 3; dx++)
            {
                At(side * dx, h + 6, 3, Block.Air);
                At(side * dx, h + 6, 2, Block.Glyphe);
                At(side * dx, h + 7, 4, Block.PierreSculptee);
                At(side * dx, h + 5, 4, Block.PierreSculptee);
            }
        }
        // Le nez, la bouche close et le menton.
        for (var y = h + 4; y <= h + 7; y++) At(0, y, 4, Block.PierreSculptee);
        for (var dx = -1; dx <= 1; dx++)
        {
            At(dx, h + 3, 4, Block.PierreSculptee);
            At(dx, h, 4, Block.PierreMoussue);
        }
        At(0, h + 3, 5, Block.PierreSculptee);
        for (var dx = -2; dx <= 2; dx++)
        {
            At(dx, h + 1, 3, Block.Air);
            At(dx, h + 1, 2, Block.Ardoise);
            if (Math.Abs(dx) < 2) At(dx, h + 2, 4, Block.PierreSculptee);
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
        for (var y = h + 1; y <= h + 2; y++) At(9, y, 5, Block.PierreSculptee);
        foreach (var (dx, dy, dz) in ((int, int, int)[])[(0, 3, 0), (0, 4, 0), (0, 5, 0), (1, 4, 0), (-1, 4, 0), (0, 4, 1), (0, 4, -1)])
            At(9 + dx, h + dy, 5 + dz, Block.Glyphe);
    }

    private void SunkenCity(Chunk chunk, int ox, int oz, Ruin r)
    {
        var h = r.Ground;
        var room = WorldConst.SeaLevel - h - 3;
        void At(int dx, int y, int dz, Block b)
        {
            if (y < WorldConst.SeaLevel - 1) Put(chunk, r.X + dx - ox, y, r.Z + dz - oz, b);
        }

        // Des colonnes en cercle, certaines brisées, parfois reliées par un linteau.
        (int X, int Z)[] ring = [(10, 0), (8, 6), (3, 10), (-3, 10), (-8, 6), (-10, 0), (-8, -6), (-3, -10), (3, -10), (8, -6)];
        for (var i = 0; i < ring.Length; i++)
        {
            var (dx, dz) = ring[i];
            var roll = Noise.Hash(Seed + 95, r.X + dx, 0, r.Z + dz);
            var tall = Math.Min(room, 3 + (int)(roll % 7));
            Foundation(chunk, ox, oz, r.X + dx, r.Z + dz, h);
            for (var y = h + 1; y <= h + tall; y++)
                At(dx, y, dz, (y - h) % 4 == 0 ? Block.Glyphe : RuinStone(r.X + dx, y, r.Z + dz, 55));
            if (tall >= 6)
                foreach (var (ex, ez) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
                    At(dx + ex, h + tall, dz + ez, Block.PierreSculptee);
            // La colonne voisine est tombée en travers.
            else if (roll % 3 == 0)
                for (var k = 1; k <= 4; k++) At(dx - Math.Sign(dx) * k, h + 1, dz, RuinStone(r.X + dx - k, h + 1, r.Z + dz, 60));
        }
        // Le dôme central, dont il reste les arceaux.
        for (var dz = -5; dz <= 5; dz++)
        for (var dx = -5; dx <= 5; dx++)
        {
            if (dx * dx + dz * dz > 30) continue;
            Foundation(chunk, ox, oz, r.X + dx, r.Z + dz, h);
            At(dx, h + 1, dz, RuinStone(r.X + dx, h + 1, r.Z + dz, 30));
            if (dx != 0 && dz != 0) continue;
            for (var y = 2; y <= Math.Min(room, 7); y++)
                if (dx * dx + dz * dz + (y - 1) * (y - 1) is >= 22 and <= 34) At(dx, h + y, dz, Block.PierreSculptee);
        }
        At(0, h + 2, 0, Block.Glyphe);
        At(0, h + 3, 0, Block.Cristal);
        if (room >= 7) At(0, h + 7, 0, Block.Glyphe);
    }

    private void Observatory(Chunk chunk, int ox, int oz, Ruin r, in Island island)
    {
        var floor = r.Ground;
        void At(int dx, int y, int dz, Block b) => Put(chunk, r.X + dx - ox, y, r.Z + dz - oz, b);

        for (var dz = -8; dz <= 8; dz++)
        for (var dx = -8; dx <= 8; dx++)
        {
            var d2 = dx * dx + dz * dz;
            if (d2 > 56) continue;
            for (var y = floor + 1; y <= floor + 12; y++) At(dx, y, dz, Block.Air);
            var ground = IslandTopAt(island, r.X + dx, r.Z + dz);
            for (var y = Math.Min(ground, floor); y < floor; y++) At(dx, y, dz, RuinStone(r.X + dx, y, r.Z + dz, 60));
            // Le sol : une étoile à quatre branches et un cercle gravé.
            At(dx, floor, dz, d2 is >= 14 and <= 18 || (dx == 0 || dz == 0) && d2 <= 36 ? Block.Glyphe : RuinStone(r.X + dx, floor, r.Z + dz, 20));
            if (d2 < 40) continue;
            var roll = Noise.Hash(Seed + 96, r.X + dx, 0, r.Z + dz);
            if (roll % 4 == 0) continue;
            for (var y = 1; y <= 1 + (int)((roll >> 8) % 4); y++) At(dx, floor + y, dz, RuinStone(r.X + dx, floor + y, r.Z + dz, 30));
        }
        // La sphère armillaire : deux grands anneaux dressés autour d'un cristal, dont l'un est rompu.
        for (var y = -5; y <= 5; y++)
        for (var a = -5; a <= 5; a++)
        {
            if (a * a + y * y is < 21 or > 30) continue;
            At(a, floor + 6 + y, 0, Block.PierreSculptee);
            if (!(a > 0 && y > 0)) At(0, floor + 6 + y, a, Block.PierreSculptee);
        }
        At(0, floor + 1, 0, Block.PierreSculptee);
        At(0, floor + 6, 0, Block.Cristal);
    }
}
