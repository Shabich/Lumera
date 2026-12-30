namespace Lumera.Core;

/// <summary>
/// Le golem-montagne endormi : le géant du bestiaire, accroupi, le menton posé par terre entre ses deux
/// poings, les genoux remontés. Toutes les mesures partent d'une seule unité, la largeur de la tête
/// (12 blocs) : le torse en fait deux, un poing un peu plus d'une demie. La tête regarde vers le sud.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int Body = 0, Limbs = 1, Face = 2, Shade = 3, Beard = 4;
    private Sculpt? _golem;

    private static Sculpt Golem()
    {
        var s = new Sculpt();
        // Le bassin, le ventre, la grande cage, et la montagne sur le dos.
        s.Mass((0, 5, -10), (10, 7, 8), Body);
        s.Mass((0, 6, -1), (10, 9, 10), Body);
        s.Mass((0, 12, 2), (12, 9, 9), Body);
        s.Mass((0, 17, -5), (9, 7.5, 9), Body);
        s.Mass((-2, 21, -6), (5, 4.5, 5), Body);
        s.Limb((0, 12, 7), (0, 8, 14), 5, 5, Body);
        foreach (var side in (int[])[-1, 1])
        {
            var arm = side < 0 ? 1 : 2;
            var leg = arm + 2;
            // L'épaule, le bras qui descend au coude, l'avant-bras couché sur le sol.
            s.Mass((side * 13.5, 14, 3), (5.2, 5, 5.2), Limbs, arm);
            s.Limb((side * 14, 13, 3), (side * 19.5, 4, 4), 3.3, 3, Limbs, arm);
            s.Mass((side * 19.5, 3, 4), (3.8, 3.8, 3.8), Body, arm);
            s.Limb((side * 19.5, 2.5, 5), (side * 14, 2.5, 19), 3, 3.2, Limbs, arm);
            // Le poing : trois doigts bien séparés et le pouce.
            s.Stone((side * 13, 3, 22.5), (4, 3, 3), 2, Limbs, arm);
            for (var k = -1; k <= 1; k++)
                s.Stone((side * 13 + k * 3, 1.8, 27.5), (0.9, 1.8, 3), 0.9, Limbs, arm);
            s.Limb((side * 9.5, 2.5, 21), (side * 7.8, 0.8, 25), 1.1, 0.9, Limbs, arm);
            // La jambe pliée, écartée du corps : la cuisse monte au genou, le tibia redescend au grand pied.
            s.Limb((side * 9, 5, -12), (side * 19, 13, -8), 4, 3.2, Limbs, leg);
            s.Mass((side * 19, 13, -8), (3.8, 3.6, 3.8), Body, leg);
            s.Limb((side * 19, 12, -9), (side * 21, 3, -17), 3, 2.8, Limbs, leg);
            s.Stone((side * 21, 2, -12.5), (3.5, 2.4, 6), 1.5, Limbs, leg);
            for (var k = -1; k <= 1; k++) s.Stone((side * 21 + k * 2.6, 1, -5.5), (0.9, 1.3, 1.6), 0.6, Limbs, leg);
        }

        // La tête, posée sur le menton : joues, front lourd, nez, paupières.
        s.Stone((0, 6.5, 18), (6, 6.5, 5.2), 2.5, Face, 5);
        s.Stone((0, 11.2, 22.8), (6.8, 1.2, 2.2), 0.8, Body, 5);
        s.Stone((0, 7.5, 23.5), (1.4, 2.8, 1.2), 0.6, Face, 5);
        foreach (var side in (int[])[-1, 1])
        {
            s.Mass((side * 4.5, 4.5, 21.5), (2.2, 2, 2.4), Face, 5);
            // Les cornes de pierre, comme celles de la bête.
            s.Limb((side * 5.5, 10, 17), (side * 10, 13, 16), 1.6, 1.2, Limbs);
            s.Limb((side * 10, 13, 16), (side * 11, 17, 17.5), 1.2, 0.7, Limbs);
            // La barbe de mousse.
            s.Mass((side * 5.5, 2, 21.5), (2, 2.8, 2), Beard);
        }
        // Des corniches dans le dos, pour grimper.
        for (var i = 0; i < 9; i++)
            s.Stone((i % 2 == 0 ? -2.5 : 2.5, 1 + i * 2, i < 5 ? -18 : -18 + (i - 4) * 1.3), (2, 0.5, 1.5), 0.2, Limbs);
        return s;
    }

    private void SleepingGolem(Chunk chunk, int ox, int oz, RarePlace p)
    {
        var g = p.Ground;
        var golem = _golem ??= Golem();
        void Set(int x, int y, int z, Block b) => Put(chunk, p.X + x - ox, g + 1 + y, p.Z + z - oz, b);

        static (Block, Block, Block) Kind(int family) =>
            (Kit.Find(family, "Pierre brute").First, Kit.Find(family, "Dalle (pierre brute)").First,
             (Block)((int)Kit.Find(family, "Dalle (pierre brute)").First + 1));
        var (body, limbs, face) = (Kind(WatcherKit), Kind(0), Kind(0));

        golem.Carve(chunk, ox, oz, p.X, g, p.Z, c =>
        {
            var n = Noise.Value3(Seed + 107, p.X + c.X, c.Y, p.Z + c.Z, 5);
            var fine = Noise.Hash(Seed + 107, p.X + c.X, c.Y, p.Z + c.Z) % 100;
            if (c.Stuff == Beard) return fine < 60 ? All(Block.Mousse) : All(Block.Feuillage);
            if (c.Stuff == Shade) return All(Block.Ardoise);
            // Le pli entre deux membres reste sombre : on lit chaque partie.
            if (c.Seam) return All(Block.Ardoise);
            var stone = c.Stuff == Face ? face : c.Stuff == Limbs ? limbs : body;
            // La mousse sur tout ce qui regarde le ciel ; le visage reste presque nu.
            if (c.Sky && c.Stuff != Face && c.Y > 3 && n > (c.Stuff == Body ? 24000 : 36000))
                return (n > 47000 ? Block.Herbe : Block.Mousse, stone.Item2, stone.Item3);
            if (c.Stuff != Face && fine < 9) return All(Block.PierreMoussue);
            return stone;
        });

        // Les yeux clos : un grand trait courbé sous une paupière claire.
        foreach (var side in (int[])[-1, 1])
        {
            // La paupière claire qui bombe, et un long trait : l'œil est fermé.
            for (var x = 2; x <= 5; x++)
                for (var y = 6; y <= 9; y++) Set(side * x, y, 24, y == 7 ? Block.Basalte : face.Item1);
            Set(side * 6, 8, 23, Block.Basalte);
        }
        // Les sillons entre les doigts.
        foreach (var side in (int[])[-1, 1])
        foreach (var x in (int[])[side * 13 - 2, side * 13 + 1])
        for (var z = 25; z <= 30; z++)
        {
            for (var y = 1; y <= 3; y++) Set(x + (side < 0 ? 0 : 1), y, z, Block.Air);
            Set(x + (side < 0 ? 0 : 1), 0, z, Block.Ardoise);
        }
        // La bouche entrouverte : lèvre sombre, coins tombants, dents.
        for (var x = -4; x <= 4; x++) Set(x, 4, 23, Block.Basalte);
        foreach (var x in (int[])[-4, 4])
        {
            Set(x, 3, 23, Block.Basalte);
            Set(x, 2, 23, Block.Basalte);
        }

        // Le chemin du cœur : on entre par la bouche.
        for (var z = -2; z <= 25; z++)
        for (var x = -1; x <= 1; x++)
        {
            Set(x, -1, z, Block.PierreSculptee);
            for (var y = 0; y <= 2; y++) Set(x, y, z, Block.Air);
            if (z % 8 == 0 && x == 0) Set(x, -1, z, Block.Glyphe);
        }
        foreach (var side in (int[])[-2, 2])
        {
            Set(side, 3, 23, Block.OsFossile);
            Set(side, 0, 23, Block.OsFossile);
            Set(side, 0, 24, Block.OsFossile);
        }
        Ellipsoid(chunk, ox, oz, p.X, g + 4, p.Z - 1, 7, 6, 7, (x, y, z) => y <= g ? Block.PierreSculptee : Block.Air);
        // Le cœur qui bat lentement.
        Ellipsoid(chunk, ox, oz, p.X, g + 5, p.Z - 1, 2, 3, 2, (x, y, z) => Block.ChapeauLueur);
        for (var y = 0; y <= 1; y++) Set(0, y, -1, Block.Glyphe);

        // Les pins sur les épaules et le dos, de l'herbe haute, deux cristaux.
        foreach (var (x, z, tall) in new[] { (14, 2, 7), (-14, 4, 8), (-11, 0, 5), (5, -9, 9), (-7, -10, 7), (8, -1, 5), (-1, -13, 6) })
        {
            var foot = golem.Top(x, z);
            for (var y = 0; y < tall; y++) Set(x, foot + y, z, Block.TroncSombre);
            for (var y = 2; y <= tall; y++)
            {
                var r = y == tall ? 0 : y > tall - 3 ? 1 : 2;
                for (var dz = -r; dz <= r; dz++)
                for (var dx = -r; dx <= r; dx++)
                    if (Math.Abs(dx) + Math.Abs(dz) <= r && (dx, dz) != (0, 0) || y == tall) Set(x + dx, foot + y, z + dz, Block.Feuillage);
            }
        }
        foreach (var x in (int[])[-13, 16])
            for (var y = 0; y < 3; y++) Set(x, golem.Top(x, 6) + y, 6, Block.Cristal);
        for (var i = 0; i < 90; i++)
        {
            var r = Noise.Hash(Seed + 108, p.X, i, p.Z);
            int x = (int)(r % 25) - 12, z = (int)((r >> 8) % 22) - 16;
            Set(x, golem.Top(x, z), z, Block.HerbeHaute);
        }
        // Une chevelure de mousse et un petit pin sur le crâne, comme la bête.
        for (var z = 14; z <= 20; z++)
        for (var x = -5; x <= 5; x++)
            if (Noise.Hash(Seed + 109, x, 0, z) % 100 < 55) Set(x, golem.Top(x, z) - 1, z, Block.Mousse);
        var crown = golem.Top(3, 16);
        for (var y = 0; y < 3; y++) Set(3, crown + y, 16, Block.TroncSombre);
        for (var y = 2; y <= 4; y++)
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
            if (y < 4 && dx * dz == 0 || dx == 0 && dz == 0) Set(3 + dx, crown + y, 16 + dz, Block.Feuillage);
        GolemShrine(chunk, ox, oz, p);
    }

    private static (Block, Block, Block) All(Block b) => (b, b, b);
}
