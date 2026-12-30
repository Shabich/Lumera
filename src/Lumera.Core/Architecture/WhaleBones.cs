namespace Lumera.Core;

/// <summary>
/// Les squelettes des baleines célestes : un long crâne aux mâchoires en lyre, une échine de vertèbres
/// distinctes qui s'affine, une cage de côtes sous laquelle on marche, les os des nageoires et la queue.
/// </summary>
public sealed partial class TerrainGenerator
{
    /// <summary>
    /// Une carcasse : où est son milieu par rapport au cimetière, vers où regarde sa tête, sa taille
    /// (en centièmes), son enfoncement dans le sol (en blocs) et si elle est abîmée.
    /// </summary>
    private readonly record struct Carcass(int X, int Z, int Ux, int Uz, int Size, int Sunk, bool Broken);

    private static readonly Carcass[] Carcasses =
        [new(-29, 1, 0, 1, 100, 0, false), new(14, -31, 1, 0, 78, 2, true), new(23, 20, 0, -1, 66, 2, true)];

    private Dictionary<(int X, int Y, int Z), Block>[]? _whales;

    /// <summary>
    /// Les os d'une carcasse, bloc par bloc, autour de son milieu (la hauteur 0 est posée sur le sol).
    /// </summary>
    private static Dictionary<(int X, int Y, int Z), Block> Skeleton(Carcass c)
    {
        var bones = new Dictionary<(int X, int Y, int Z), Block>();
        var k = c.Size / 100.0;
        const int Sea = 6;
        var slab = Kit.Find(Sea, "Dalle (pierre polie)").First;
        var thin = Kit.Find(Sea, "Colonnette").First;
        int R(double v) => (int)Math.Round(v * k, MidpointRounding.AwayFromZero);

        // Une case du dessin (côté, hauteur, vers la tête), tournée dans le sens de la carcasse.
        void Cell(int side, int up, int along, Block block) =>
            bones[(c.Ux * along - c.Uz * side, up - c.Sunk, c.Uz * along + c.Ux * side)] = block;
        void Plot(double side, double up, double along, Block block) => Cell(R(side), R(up), R(along), block);
        // Un os droit d'un bloc d'épaisseur, d'un point à un autre (mesures à pleine taille).
        void Bone((double S, double H, double A) a, (double S, double H, double A) b, Block block)
        {
            var steps = 1 + 2 * (int)(k * Math.Max(Math.Abs(b.S - a.S), Math.Max(Math.Abs(b.H - a.H), Math.Abs(b.A - a.A))));
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (double)steps;
                Plot(a.S + (b.S - a.S) * t, a.H + (b.H - a.H) * t, a.A + (b.A - a.A) * t, block);
            }
        }

        // L'échine : elle monte au-dessus de la poitrine puis redescend jusqu'à la queue.
        (double A, double H)[] line = [(-30, 0), (-22, 0.8), (-13, 4), (-4, 9), (4, 9.5), (10, 7)];
        double Height(double a)
        {
            for (var i = 1; i < line.Length; i++)
                if (a <= line[i].A)
                    return line[i - 1].H + (line[i].H - line[i - 1].H) * (a - line[i - 1].A) / (line[i].A - line[i - 1].A);
            return line[^1].H;
        }

        // Une vertèbre tous les trois blocs : deux blocs d'os, puis un creux avec son disque mince.
        var count = 0;
        for (var a = R(8); a >= R(-30); a -= 3, count++)
        {
            var full = a / k;
            var h = R(Height(full));
            var wide = full > -19 && c.Size > 70 ? 1 : 0;
            for (var s = -wide; s <= wide; s++)
            {
                Cell(s, h, a, Block.OsFossile);
                Cell(s, h, a + 1, s == 0 ? Block.OsFossile : slab);
            }
            if (full > -16) Cell(0, h - 1, a, Block.OsFossile);
            Cell(0, h, a - 1, slab);
            // L'apophyse dressée sur le dos.
            if (full > -20) Cell(0, h + 1, a, full > -12 ? thin : slab);
            if (full is > -8 and < 8) Cell(0, h + 2, a, thin);

            // Les côtes : une paire par vertèbre de poitrine, en arche qui revient vers le sol.
            if (full is < -9 or > 8.5) continue;
            var far = (full - 1) / 13;
            var out_ = R(9 * (1 - far * far * 0.6));
            foreach (var side in (int[])[-1, 1])
            {
                // Une carcasse abîmée a perdu le bas de certaines côtes.
                var end = c.Broken && (count * 2 + side + 1) % 5 == 0 ? 1.1 : 2.45;
                for (var i = 0; i <= 60; i++)
                {
                    var t = end * i / 60;
                    int rs = side * (int)Math.Round(1 + (out_ - 1) * Math.Sin(t)),
                        rh = (int)Math.Round(h * 0.44 + h * 0.56 * Math.Cos(t));
                    Cell(rs, Math.Max(0, rh), a, t < 0.5 && rh >= h ? slab : Block.OsFossile);
                }
            }
        }

        // La queue à plat sur le sol : deux lobes et l'échancrure, en dalles.
        for (var d = 0; d <= R(7); d++)
        {
            int outer = 1 + d * 14 / 10, inner = d > R(4) ? (d - R(4)) * 2 : 0;
            for (var s = inner; s <= outer; s++)
            {
                Cell(s, 0, R(-30) - d, s == outer ? Block.OsFossile : slab);
                Cell(-s, 0, R(-30) - d, s == outer ? Block.OsFossile : slab);
            }
        }

        // La boîte du crâne, bombée, qui repose sur sa base.
        for (var a = R(10); a <= R(16); a++)
        for (var s = -R(4); s <= R(4); s++)
        {
            var corner = Math.Abs(s) == R(4) || a == R(10);
            for (var y = R(2); y <= R(6) - (corner ? 1 : 0); y++) Cell(s, y, a, Block.OsFossile);
            if (Math.Abs(s) < R(3) && a > R(10)) Cell(s, R(6) + 1, a, slab);
        }
        for (var y = 0; y < R(2); y++) Cell(0, y, R(11), Block.OsFossile);

        // Le long bec plat qui s'effile, avec sa gouttière au milieu.
        for (var a = R(17); a <= R(32); a++)
        {
            var t = (a / k - 17) / 15;
            int wide = R(3.6 * (1 - t) + 0.3), h = R(5 - 3.2 * t);
            for (var s = -wide; s <= wide; s++)
            {
                Cell(s, h, a, s == 0 && wide > 0 || Math.Abs(s) == wide && wide > 1 ? slab : Block.OsFossile);
                if (t < 0.4 && s != 0) Cell(s, h - 1, a, Block.OsFossile);
            }
        }

        foreach (var side in (int[])[-1, 1])
        {
            // L'arcade et son orbite vide.
            Bone((side * 4, 5, 17), (side * 8, 4, 15), Block.OsFossile);
            Bone((side * 8, 4, 15), (side * 8, 4, 12), Block.OsFossile);
            Bone((side * 8, 4, 12), (side * 4, 4, 12), Block.OsFossile);
            Bone((side * 4, 5, 16), (side * 7, 4, 15), Block.OsFossile);

            // La mâchoire du bas, arquée vers l'extérieur : de dessus, une lyre.
            foreach (var up in (int[])[0, 1])
            {
                Bone((side * 5, 2 + up, 12), (side * 9, 0 + up, 20), Block.OsFossile);
                Bone((side * 9, 0 + up, 20), (side * 7, 0 + up, 28), Block.OsFossile);
            }
            Bone((side * 7, 0, 28), (side * 1, 0, 34), Block.OsFossile);
            Bone((side * 7, 1, 28), (side * 1, 1, 34), slab);

            // La nageoire : un gros os du bras, les deux os de l'avant-bras, quatre doigts en osselets.
            Bone((side * 7, 3, 7), (side * 11, 1, 6), Block.OsFossile);
            Bone((side * 7, 3, 6), (side * 11, 1, 5), Block.OsFossile);
            Bone((side * 12, 0, 7), (side * 15, 0, 7), Block.OsFossile);
            Bone((side * 12, 0, 4), (side * 15, 0, 3), Block.OsFossile);
            var finger = 0;
            foreach (var from in (int[])[8, 6, 4, 2])
            {
                var drift = finger++ * 0.7;
                for (var s = 16; s <= 21 - finger / 2; s++)
                    if (s != 18) Plot(side * s, 0, from - drift * (s - 16) / 4, s < 19 ? Block.OsFossile : slab);
            }
        }
        return bones;
    }

    private void WhaleGraveyard(Chunk chunk, int ox, int oz, RarePlace p)
    {
        for (var i = 0; i < 70; i++)
        {
            var r = Noise.Hash(Seed + 106, p.X, i, p.Z);
            int x = p.X + (int)(r % 101) - 50, z = p.Z + (int)((r >> 8) % 101) - 50;
            Put(chunk, x - ox, p.Ground + 1, z - oz, (r >> 16) % 3 == 0 ? Block.Cristal : Block.FleurAzur);
        }
        var whales = _whales ??= [.. Carcasses.Select(Skeleton)];
        for (var i = 0; i < whales.Length; i++)
        {
            var c = Carcasses[i];
            foreach (var ((x, y, z), block) in whales[i])
                Put(chunk, p.X + c.X + x - ox, p.Ground + 1 + y, p.Z + c.Z + z - oz, block);
            // Le souffle resté là, pris en cristal, au sommet du crâne.
            var a = 13 * c.Size / 100;
            var top = p.Ground + 1 + 6 * c.Size / 100 + 2 - c.Sunk;
            Put(chunk, p.X + c.X + c.Ux * a - ox, top, p.Z + c.Z + c.Uz * a - oz, Block.CristalAzur);
        }
        WhaleMemorial(chunk, ox, oz, p);
    }
}
