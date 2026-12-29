namespace Lumera.Core;

/// <summary>
/// Les fissures d'un bloc qu'on casse : huit étapes, toujours le même dessin.
/// Chaque étape reprend la précédente et l'allonge.
/// </summary>
public static class Cracks
{
    public const int Stages = 8, Size = 16;

    /// <summary>L'étape (de 0 à 7) pour une avancée de 0 à 1.</summary>
    public static int Stage(double progress) => Math.Clamp((int)(progress * Stages), 0, Stages - 1);

    // Les pixels fissurés, dans l'ordre où ils apparaissent.
    private static readonly (int X, int Y)[] Order = Draw();

    /// <summary>Les pixels fissurés à cette étape (ligne par ligne).</summary>
    public static bool[] Mask(int stage)
    {
        var mask = new bool[Size * Size];
        var count = Order.Length * (Math.Clamp(stage, 0, Stages - 1) + 1) / Stages;
        for (var i = 0; i < count; i++) mask[Order[i].Y * Size + Order[i].X] = true;
        return mask;
    }

    private static (int, int)[] Draw()
    {
        // Six branches qui partent du centre en zigzag et grandissent ensemble.
        var random = new Random(11);
        var branches = new List<(int X, int Y)>[6];
        for (var b = 0; b < branches.Length; b++)
        {
            var angle = b * Math.Tau / branches.Length + 0.4;
            double x = Size / 2.0, y = Size / 2.0;
            branches[b] = [];
            while (x >= 0 && x < Size && y >= 0 && y < Size)
            {
                branches[b].Add(((int)x, (int)y));
                var bend = angle + (random.NextDouble() - 0.5) * 2;
                x += Math.Cos(bend);
                y += Math.Sin(bend);
            }
        }
        var seen = new HashSet<(int, int)>();
        var order = new List<(int, int)>();
        for (var step = 0; step < branches.Max(b => b.Count); step++)
            foreach (var branch in branches)
                if (step < branch.Count && seen.Add(branch[step]))
                    order.Add(branch[step]);
        return [.. order];
    }
}
