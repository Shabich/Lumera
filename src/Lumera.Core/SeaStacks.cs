namespace Lumera.Core;

/// <summary>Au large : des aiguilles de roche coiffées de verdure, parfois deux réunies par une arche.</summary>
public sealed partial class TerrainGenerator
{
    private const int StackCell = 56;

    /// <summary>L'aiguille de cette case de 56×56 : centre, fond, hauteur hors de l'eau, rayon, arche.</summary>
    public (int X, int Bed, int Z, int Top, int Radius, bool Arch)? StackIn(int cx, int cz)
    {
        if (Relief < 2) return null;
        var r = Noise.Hash(Seed + 210, cx, 0, cz);
        if (r % 3 != 0) return null;
        var x = cx * StackCell + 16 + (int)((r >> 4) % 24);
        var z = cz * StackCell + 16 + (int)((r >> 10) % 24);
        var bed = HeightAt(x, z);
        // Au vrai large seulement : ni plage, ni lac.
        if (bed > WorldConst.SeaLevel - 7 || IsLake(x, z) || HeightAt(x + 20, z) > WorldConst.SeaLevel - 4 ||
            HeightAt(x - 20, z) > WorldConst.SeaLevel - 4) return null;
        return (x, bed, z, 7 + (int)((r >> 16) % 14), 3 + (int)((r >> 22) % 3), (r >> 26) % 3 == 0);
    }

    private bool NearStack(int x, int z, int margin)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)StackCell);
        for (var cz = Cell(z - margin - 16); cz <= Cell(z + margin + 16); cz++)
        for (var cx = Cell(x - margin - 16); cx <= Cell(x + margin + 16); cx++)
            if (StackIn(cx, cz) is { } s && Math.Abs(s.X - x) < margin + 14 && Math.Abs(s.Z - z) < margin + 14) return true;
        return false;
    }

    private void PlaceStacks(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)StackCell);
        for (var cz = Cell(oz - 24); cz <= Cell(oz + 39); cz++)
        for (var cx = Cell(ox - 24); cx <= Cell(ox + 39); cx++)
        {
            if (StackIn(cx, cz) is not { } s) continue;
            Pillar(chunk, ox, oz, s.X, s.Z, s.Bed, WorldConst.SeaLevel + s.Top, s.Radius);
            if (!s.Arch) continue;
            // Une sœur plus petite à l'est, et le pont de roche entre les deux.
            const int Span = 11;
            var low = WorldConst.SeaLevel + s.Top * 2 / 3;
            Pillar(chunk, ox, oz, s.X + Span, s.Z, HeightAt(s.X + Span, s.Z), low + 2, s.Radius - 1);
            for (var i = 0; i <= Span; i++)
            {
                var sag = (int)Math.Round(2 * Math.Sin(Math.PI * i / Span));
                for (var side = -1; side <= 0; side++)
                {
                    for (var y = low - 4 + sag; y <= low - 1 + sag; y++) Put(chunk, s.X + i - ox, y, s.Z + side - oz, Stone(y));
                    Put(chunk, s.X + i - ox, low + sag, s.Z + side - oz, Block.Herbe);
                }
            }
        }
    }

    private static Block Stone(int y) => ((y / 4) % 3) switch { 0 => Block.Calcaire, _ => Block.Pierre };

    /// <summary>Une colonne posée sur le fond, qui s'affine en montant, au bord irrégulier.</summary>
    private void Pillar(Chunk chunk, int ox, int oz, int x, int z, int bed, int top, int radius)
    {
        if (HasDecor)
        {
            KarstPillar(chunk, ox, oz, x, z, bed, top, radius);
            return;
        }
        var reach = radius + (HasAbysses ? 10 : 2);
        for (var dz = -reach; dz <= reach; dz++)
        for (var dx = -reach; dx <= reach; dx++)
        {
            int lx = x + dx - ox, lz = z + dz - oz;
            if ((uint)lx >= 16 || (uint)lz >= 16) continue;
            var rough = Noise.Hash(Seed + 211, x + dx, 0, z + dz) % 100 / 100.0;
            var far = Math.Sqrt(dx * dx + dz * dz) + rough * 0.9;
            for (var y = bed - 1; y <= top; y++)
            {
                var rise = Math.Clamp((y - bed) / (double)Math.Max(1, top - bed), 0, 1);
                // Large au pied, étroit à mi-hauteur, un chapeau un peu débordant.
                var wide = radius + 1.5 - 2.5 * rise + (y >= top - 1 ? 1 : 0);
                // Dans les mondes aux mers creusées, le pied s'évase au fond : pas de tuyau de 70 blocs.
                if (HasAbysses && y < WorldConst.SeaLevel - 8) wide += Math.Min(8, (WorldConst.SeaLevel - 8 - y) * 0.13);
                if (far > wide) continue;
                chunk.Set(lx, y, lz, y == top ? Block.Herbe : Stone(y));
                if (y != top) continue;
                var green = Noise.Hash(Seed + 212, x + dx, y, z + dz) % 100;
                if (green < 25) chunk.Set(lx, y + 1, lz, Block.HerbeHaute);
                else if (green < 34) chunk.Set(lx, y + 1, lz, Block.Fougere);
                else if (dx == 0 && dz == 0)
                {
                    for (var up = 1; up <= 3; up++) chunk.Set(lx, y + up, lz, Block.TroncSombre);
                    chunk.Set(lx, y + 4, lz, Block.Feuillage);
                }
            }
        }
        // La couronne du petit arbre.
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
            if (dx * dx + dz * dz is > 0 and <= 5)
                Put(chunk, x + dx - ox, top + 3 + (dx * dx + dz * dz <= 1 ? 1 : 0), z + dz - oz, Block.Feuillage);
    }
}
