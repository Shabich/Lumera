namespace Lumera.Core;

/// <summary>
/// Les renards. La grande renarde assise se mesure en « têtes » : sa tête fait 8 blocs de haut, assise elle
/// en fait trois avec les oreilles, ses neuf queues s'ouvrent en éventail sur un peu plus de deux têtes.
/// </summary>
internal static partial class YshaelDrawing
{
    private static Block Fur(int x, int y, int z) => K(Canyon, "Pierre polie");
    private static Block White(int x, int y, int z) => K(Ciel, "Pierre polie");

    /// <summary>Le dessus de la terrasse, où la renarde est assise.</summary>
    private const int Seat = Tier + 1;

    /// <summary>Les directions des neuf queues, de gauche à droite (sin et cos de -88° à 88°).</summary>
    private static readonly (double X, double Y)[] Fan =
    [
        (-0.999, 0.05), (-0.914, 0.407), (-0.743, 0.669), (-0.423, 0.906), (0, 1),
        (0.423, 0.906), (0.743, 0.669), (0.914, 0.407), (0.999, 0.05),
    ];

    private static void GreatFox(Pen p)
    {
        const double S = Seat;
        // Les neuf queues, d'abord : le corps passe devant. Deux roux alternés, pour bien les compter.
        for (var i = 0; i < 9; i++)
        {
            var (ux, uy) = Fan[i];
            var dark = i % 2 == 1;
            var length = dark ? 17.0 : 21.0;
            var z = dark ? 18.0 : 20.0;
            var start = (X: ux * 2, Y: S + 4, Z: 21.0);
            var tip = (X: ux * length, Y: S + 5 + uy * length, Z: z);
            // Une courbe qui part à l'horizontale puis se redresse.
            var bend = (X: ux * length * 0.9, Y: S + 4 + uy * length * 0.5, Z: z);
            const int Steps = 48;
            for (var k = 0; k <= Steps; k++)
            {
                var t = k / (double)Steps;
                double a = (1 - t) * (1 - t), b = 2 * t * (1 - t), c = t * t;
                var (cx, cy, cz) = (start.X * a + bend.X * b + tip.X * c, start.Y * a + bend.Y * b + tip.Y * c, start.Z * a + bend.Z * b + tip.Z * c);
                // Fine à la naissance, touffue aux deux tiers, en pointe au bout.
                var r = t < 0.7 ? 0.7 + t * 2 : 2.1 * (1 - (t - 0.7) / 0.3) + 0.5;
                p.Ball(cx, cy, cz, r, r, r, (x, y, w) => t > 0.74 ? White(x, y, w) : dark ? K(Canyon, "Briques") : Fur(x, y, w));
            }
        }
        // L'arrière-train et les pattes de derrière, repliées.
        foreach (var s in (int[])[-1, 1])
        {
            p.Ball(s * 4.2, S + 3.4, 22.5, 3.1, 3.8, 4.2, (x, y, z) => Fur(x, y, z));
            p.Limb((s * 5, S + 1.3, 23), (s * 5.2, S + 0.6, 28), 1.6, 1.2, (x, y, z) => Fur(x, y, z));
            p.Ball(s * 5.2, S + 0.5, 28.6, 1.3, 1.1, 1.6, (x, y, z) => White(x, y, z));
        }
        // Le corps dressé, le poitrail blanc.
        p.Limb((0, S + 4, 22), (0, S + 11, 24), 4.6, 3.3, (x, y, z) =>
            z >= 24.2 + (y - S - 4) * 0.3 && Math.Abs(x) <= 2 ? White(x, y, z) : Fur(x, y, z));
        // Les pattes de devant, droites.
        foreach (var s in (int[])[-1, 1])
        {
            p.Limb((s * 2.4, S + 9, 25.5), (s * 2.4, S + 1, 27), 1.5, 1.1, (x, y, z) => Fur(x, y, z));
            p.Ball(s * 2.4, S + 0.6, 27.8, 1.3, 1.2, 1.8, (x, y, z) => White(x, y, z));
        }
        // Le collier et son grelot.
        for (var z = 19; z <= 30; z++)
        for (var x = -5; x <= 5; x++)
            if (!p.Empty(x, Seat + 11, z) && p.Get(x, Seat + 11, z) != (ushort)Block.TroncVoute)
                p.Set(x, Seat + 11, z, K(Fonds, "Étoffe brodée"));
        p.Set(0, Seat + 10, 28, Block.AmbreBraise);

        // La tête : huit de haut.
        const double H = S + 15.5, Z = 25;
        p.Ball(0, H, Z, 4.4, 3.9, 3.8, (x, y, z) => Fur(x, y, z));
        foreach (var s in (int[])[-1, 1])
        {
            // Les joues blanches, en pointe.
            p.Ball(s * 2.9, H - 1.7, Z + 0.6, 2.4, 1.6, 2.8, (x, y, z) => White(x, y, z));
            p.Set(s * 5, (int)(H - 2), (int)Z, White(0, 0, 0));
        }
        // Le museau fin : roux dessus, blanc dessous.
        p.Limb((0, H - 1.2, Z + 2.5), (0, H - 2, Z + 6), 2.1, 0.9, (x, y, z) => y >= H - 1.4 ? Fur(x, y, z) : White(x, y, z));
        p.Set(0, (int)(H - 1.5), (int)(Z + 7), K(Fonds, "Pierre polie"));
        // Les yeux mi-clos, rusés : une amande d'ambre soulignée de sombre.
        foreach (var s in (int[])[-1, 1])
        {
            var y = (int)H;
            foreach (var (a, dy, block) in ((int, int, Block)[])[(1, 0, K(Fonds, "Pierre polie")), (2, 0, Block.AmbreBraise), (3, 1, K(Fonds, "Pierre polie")), (1, -1, K(Ciel, "Pierre polie")), (2, -1, K(Ciel, "Pierre polie"))])
            {
                var z = (int)Z + 6;
                while (z > Z && p.Empty(s * a, y + dy, z)) z--;
                p.Set(s * a, y + dy, z, block);
            }
        }
        // Le signe de la chance sur le front.
        var fz = (int)Z + 5;
        while (fz > Z && p.Empty(0, (int)H + 2, fz)) fz--;
        p.Set(0, (int)H + 2, fz, Block.Glyphe);
        // Les grandes oreilles, l'intérieur clair.
        foreach (var s in (int[])[-1, 1])
        {
            p.Limb((s * 2.6, H + 2.5, Z - 0.5), (s * 4.6, H + 8.5, Z - 1), 1.9, 0.35, (x, y, z) => y >= H + 7 ? K(Fonds, "Pierre polie") : Fur(x, y, z));
            for (var y = (int)H + 3; y <= (int)H + 6; y++)
            {
                var x = (int)Math.Round(s * (2.6 + (y - H - 2.5) / 3));
                var z = (int)Z + 3;
                while (z > Z - 3 && p.Empty(x, y, z)) z--;
                if (z > Z - 3) p.Set(x, y, z, White(x, y, z));
            }
        }
        Smooth(p, -20, 20, Seat, Seat + 25, 17, 33);
    }

    /// <summary>Les gradins s'arrondissent : des dalles et des escaliers à la place des arêtes du roux et du blanc.</summary>
    private static void Smooth(Pen p, int x0, int x1, int y0, int y1, int z0, int z1)
    {
        var fur = K(Canyon, "Pierre polie");
        var white = K(Ciel, "Pierre polie");
        var changes = new List<(int, int, int, Block)>();
        ReadOnlySpan<(int X, int Z, int High)> sides = [(0, 1, North), (1, 0, West), (0, -1, South), (-1, 0, East)];
        for (var y = y0; y <= y1; y++)
        for (var z = z0; z <= z1; z++)
        for (var x = x0; x <= x1; x++)
        {
            var id = (Block)p.Get(x, y, z);
            var family = id == fur ? Canyon : id == white ? Ciel : -1;
            if (family < 0) continue;
            var up = p.Empty(x, y + 1, z);
            var down = p.Empty(x, y - 1, z) && y > y0;
            if (up == down) continue;
            var open = 0;
            var high = -1;
            foreach (var (dx, dz, h) in sides)
                if (p.Empty(x + dx, y, z + dz))
                {
                    open++;
                    // La marche haute est du côté plein, à l'opposé du vide.
                    if (!p.Empty(x - dx, y, z - dz)) high = h;
                }
            if (open >= 3) changes.Add((x, y, z, K(family, "Dalle (pierre polie)", up ? 0 : 1)));
            else if (high >= 0) changes.Add((x, y, z, K(family, "Escalier (pierre polie)", high + (down ? 4 : 0))));
        }
        foreach (var (x, y, z, b) in changes) p.Set(x, y, z, b);
    }

    /// <summary>
    /// Un petit renard assis (unité : sa tête, 2 blocs), sur son socle, tourné vers <paramref name="front"/>.
    /// Trois de large, quatre de haut : on le pose dans les salles, les pavillons et le long de l'allée.
    /// </summary>
    public static void SmallFox(Action<int, int, int, Block> set, int x, int y, int z, int front)
    {
        var (fx, fz) = front switch { South => (0, 1), North => (0, -1), East => (1, 0), _ => (-1, 0) };
        var (rx, rz) = (-fz, fx);
        void P(int across, int up, int ahead, Block b) => set(x + rx * across + fx * ahead, y + up, z + rz * across + fz * ahead, b);
        var back = (front + 2) & 3;
        // Le côté du monde où se trouve « across = -1 » : les oreilles pointent vers l'extérieur.
        var left = front is North or South ? (rx > 0 ? West : East) : (rz > 0 ? North : South);
        var right = (left + 2) & 3;
        for (var a = -1; a <= 1; a++)
        {
            P(a, 0, 0, K(Vallees, "Grandes dalles"));
            P(a, 0, -1, K(Vallees, "Grandes dalles"));
        }
        // Les cuisses rondes de chaque côté du poitrail blanc, et les pattes.
        P(0, 1, 0, K(Ciel, "Pierre polie"));
        P(0, 1, -1, K(Canyon, "Pierre polie"));
        P(-1, 1, -1, K(Canyon, "Escalier (pierre polie)", left));
        P(1, 1, -1, K(Canyon, "Escalier (pierre polie)", right));
        P(-1, 1, 0, K(Ciel, "Dalle (pierre polie)"));
        P(1, 1, 0, K(Ciel, "Dalle (pierre polie)"));
        // La tête, plus large que le cou, le museau et les oreilles.
        P(0, 2, 0, K(Canyon, "Pierre polie"));
        P(-1, 2, 0, K(Canyon, "Escalier (pierre polie)", left + 4));
        P(1, 2, 0, K(Canyon, "Escalier (pierre polie)", right + 4));
        P(0, 2, 1, K(Ciel, "Dalle (pierre polie)"));
        P(-1, 3, 0, K(Canyon, "Escalier (pierre polie)", left));
        P(1, 3, 0, K(Canyon, "Escalier (pierre polie)", right));
        // La queue dressée.
        P(0, 1, -2, K(Canyon, "Escalier (pierre polie)", back));
        P(0, 2, -2, K(Ciel, "Dalle (pierre polie)"));
    }
}
