namespace Lumera.Core;

/// <summary>Comment un bloc fin s'accroche à ses voisins.</summary>
public enum Connect { None, Fence, Wall, Pane, Rail }

public static partial class Kit
{
    /// <summary>Un volume, en seizièmes de bloc. Tile : -1 pour la texture du bloc, 1 à 3 pour une autre de la famille.</summary>
    private static Box B(int x0, int y0, int z0, int x1, int y1, int z1, int tile = -1) =>
        new(x0 / 16f, y0 / 16f, z0 / 16f, x1 / 16f, y1 / 16f, z1 / 16f, tile);

    /// <summary>
    /// Fait tourner des volumes d'un quart de tour par cran. Les formes sont dessinées avec le dos au nord
    /// (z petit) ; les crans suivants mettent le dos à l'est, au sud puis à l'ouest.
    /// </summary>
    public static Box[] Turn(Box[] boxes, int quarters)
    {
        for (var i = 0; i < (quarters & 3); i++)
            boxes = [.. boxes.Select(b => new Box(1 - b.Z1, b.Y0, b.X0, 1 - b.Z0, b.Y1, b.X1, b.Tile))];
        return boxes;
    }

    private static readonly Box[] CubeShape = [B(0, 0, 0, 16, 16, 16)];
    private static readonly Box[] SlabShape = [B(0, 0, 0, 16, 8, 16)];
    private static readonly Box[] StairShape = [B(0, 0, 0, 16, 8, 16), B(0, 8, 0, 16, 16, 8)];

    private static readonly Box[] LadderShape =
        [B(2, 0, 0, 4, 16, 3, 1), B(12, 0, 0, 14, 16, 3, 1), B(4, 2, 0, 12, 4, 2), B(4, 6, 0, 12, 8, 2), B(4, 10, 0, 12, 12, 2), B(4, 14, 0, 12, 16, 2)];

    // ----- Pierre -----
    private static readonly Box[] PillarShape = [B(3, 0, 3, 13, 16, 13)];
    private static readonly Box[] ColumnShape = // cannelée
        [B(4, 0, 4, 12, 16, 12), B(6, 0, 3, 10, 16, 4), B(6, 0, 12, 10, 16, 13), B(3, 0, 6, 4, 16, 10), B(12, 0, 6, 13, 16, 10)];
    private static readonly Box[] PlinthShape = [B(0, 0, 0, 16, 4, 16), B(1, 4, 1, 15, 6, 15), B(3, 6, 3, 13, 16, 13)];
    private static readonly Box[] CapitalShape = [B(3, 0, 3, 13, 9, 13), B(2, 9, 2, 14, 11, 14), B(1, 11, 1, 15, 13, 15), B(0, 13, 0, 16, 16, 16)];
    private static readonly Box[] CorniceShape = [B(0, 0, 0, 16, 6, 6), B(0, 6, 0, 16, 11, 10), B(0, 11, 0, 16, 16, 15)];
    private static readonly Box[] ArchShape = // un demi-arc appuyé à l'ouest, à retourner pour l'autre côté
        [B(0, 0, 4, 3, 16, 12), B(3, 6, 4, 6, 16, 12), B(6, 10, 4, 10, 16, 12), B(10, 12, 4, 16, 16, 12)];
    private static readonly Box[] MerlonShape = [B(0, 0, 0, 16, 8, 16), B(0, 8, 0, 6, 16, 16), B(10, 8, 0, 16, 16, 16)];
    private static readonly Box[] PanelShape = [B(0, 0, 0, 16, 16, 3), B(2, 2, 3, 14, 4, 4), B(2, 12, 3, 14, 14, 4), B(2, 4, 3, 4, 12, 4), B(12, 4, 3, 14, 12, 4), B(6, 6, 3, 10, 10, 4)];
    private static readonly Box[] BollardShape = [B(5, 0, 5, 11, 9, 11), B(4, 9, 4, 12, 11, 12), B(6, 11, 6, 10, 15, 10)];
    private static readonly Box[] BasinShape = [B(5, 0, 5, 11, 5, 11), B(1, 5, 1, 15, 8, 15), B(1, 8, 1, 15, 13, 3), B(1, 8, 13, 15, 13, 15), B(1, 8, 3, 3, 13, 13), B(13, 8, 3, 15, 13, 13), B(3, 8, 3, 13, 11, 13, 2)];
    private static readonly Box[] UrnShape = [B(5, 0, 5, 11, 2, 11), B(3, 2, 3, 13, 10, 13), B(5, 10, 5, 11, 12, 11), B(4, 12, 4, 12, 14, 12)];
    private static readonly Box[] SteleShape = [B(2, 0, 5, 14, 3, 11), B(3, 3, 6, 13, 13, 10), B(4, 13, 6, 12, 15, 10), B(6, 15, 6, 10, 16, 10)];
    private static readonly Box[] FingerShape = [B(2, 0, 0, 14, 10, 16), B(4, 10, 0, 12, 13, 16)];
    private static readonly Box[] FingerTipShape =
        [B(2, 0, 0, 14, 8, 13), B(3, 0, 13, 13, 6, 15), B(4, 8, 0, 12, 11, 11), B(5, 11, 3, 11, 12, 10, 1)];
    private static readonly Box[] StepShape = [B(0, 0, 0, 16, 4, 16)];
    private static readonly Box[] PavingShape = [B(0, 0, 0, 16, 2, 16)];
    private static readonly Box[] ThinPillarShape = [B(5, 0, 5, 11, 16, 11)];

    // ----- Bois -----
    private static readonly Box[] BeamShape = [B(0, 10, 5, 16, 16, 11, 1)];
    private static readonly Box[] PostShape = [B(5, 0, 5, 11, 16, 11, 1), B(4, 0, 4, 12, 2, 12), B(4, 14, 4, 12, 16, 12)];
    private static readonly Box[] TrapShape = [B(0, 0, 0, 16, 3, 16)];
    private static readonly Box[] ShutterShape = [B(1, 1, 0, 3, 15, 2), B(13, 1, 0, 15, 15, 2), B(3, 2, 0, 13, 4, 2), B(3, 5, 0, 13, 7, 2), B(3, 8, 0, 13, 10, 2), B(3, 11, 0, 13, 13, 2)];
    private static readonly Box[] GateShape = [B(0, 0, 7, 2, 16, 9), B(14, 0, 7, 16, 16, 9), B(2, 4, 7, 14, 7, 9), B(2, 11, 7, 14, 14, 9), B(7, 7, 7, 9, 11, 9)];
    private static readonly Box[] TableShape = [B(0, 12, 0, 16, 15, 16), B(1, 0, 1, 4, 12, 4, 1), B(12, 0, 1, 15, 12, 4, 1), B(1, 0, 12, 4, 12, 15, 1), B(12, 0, 12, 15, 12, 15, 1)];
    private static readonly Box[] ChairShape = [B(3, 7, 3, 13, 9, 13), B(3, 0, 3, 5, 7, 5, 1), B(11, 0, 3, 13, 7, 5, 1), B(3, 0, 11, 5, 7, 13, 1), B(11, 0, 11, 13, 7, 13, 1), B(3, 9, 3, 5, 16, 5, 1), B(11, 9, 3, 13, 16, 5, 1), B(5, 11, 3, 11, 15, 4)];
    private static readonly Box[] BenchShape = [B(0, 6, 4, 16, 9, 13), B(1, 0, 5, 3, 6, 12, 1), B(13, 0, 5, 15, 6, 12, 1), B(0, 11, 3, 16, 15, 5), B(1, 9, 3, 3, 11, 5, 1), B(13, 9, 3, 15, 11, 5, 1)];
    private static readonly Box[] StoolShape = [B(4, 8, 4, 12, 10, 12), B(5, 0, 5, 7, 8, 7, 1), B(9, 0, 5, 11, 8, 7, 1), B(5, 0, 9, 7, 8, 11, 1), B(9, 0, 9, 11, 8, 11, 1)];
    private static readonly Box[] BarrelShape = [B(3, 0, 3, 13, 16, 13), B(2, 2, 2, 14, 14, 14), B(2, 3, 2, 14, 5, 14, 1), B(2, 11, 2, 14, 13, 14, 1)];
    private static readonly Box[] CrateShape = [B(1, 0, 1, 15, 14, 15), B(0, 0, 0, 2, 15, 2, 1), B(14, 0, 0, 16, 15, 2, 1), B(0, 0, 14, 2, 15, 16, 1), B(14, 0, 14, 16, 15, 16, 1), B(2, 13, 0, 14, 15, 2, 1), B(2, 13, 14, 14, 15, 16, 1)];
    private static readonly Box[] ShelfShape = [B(0, 0, 0, 2, 16, 7, 1), B(14, 0, 0, 16, 16, 7, 1), B(2, 0, 0, 14, 2, 7), B(2, 7, 0, 14, 9, 7), B(2, 14, 0, 14, 16, 7), B(2, 0, 0, 14, 16, 1, 1),
        B(3, 2, 1, 5, 7, 5, 2), B(5, 2, 1, 7, 6, 5, 3), B(9, 2, 1, 12, 5, 5, 2), B(3, 9, 1, 6, 13, 5, 3), B(7, 9, 1, 9, 14, 5, 2), B(10, 9, 1, 13, 12, 4, 3)];
    private static readonly Box[] WindowShape = [B(0, 0, 6, 16, 2, 10), B(0, 14, 6, 16, 16, 10), B(0, 2, 6, 2, 14, 10), B(14, 2, 6, 16, 14, 10), B(7, 2, 7, 9, 14, 9, 1), B(2, 7, 7, 7, 9, 9, 1), B(9, 7, 7, 14, 9, 9, 1), B(0, 0, 10, 16, 2, 13)];
    private static readonly Box[] PlanterShape = [B(1, 0, 3, 15, 7, 13), B(2, 7, 4, 14, 8, 12, 1), B(3, 8, 6, 5, 13, 8, 2), B(7, 8, 8, 9, 15, 10, 2), B(11, 8, 6, 13, 12, 8, 2), B(2, 12, 5, 6, 15, 9, 3), B(6, 14, 7, 10, 16, 11, 3), B(10, 11, 5, 14, 14, 9, 3)];

    // ----- Étoffe -----
    private static readonly Box[] CarpetShape = [B(0, 0, 0, 16, 1, 16)];
    private static readonly Box[] CushionShape = [B(2, 0, 2, 14, 4, 14), B(3, 4, 3, 13, 6, 13), B(7, 6, 7, 9, 7, 9, 1)];
    private static readonly Box[] BannerShape = [B(0, 14, 0, 16, 16, 2, 1), B(2, 2, 0, 14, 14, 1), B(2, 0, 0, 6, 2, 1), B(10, 0, 0, 14, 2, 1)];
    private static readonly Box[] AwningShape = [B(0, 12, 0, 16, 14, 5), B(0, 10, 5, 16, 12, 9), B(0, 8, 9, 16, 10, 13), B(0, 5, 13, 16, 8, 14)];

    // ----- Lumière -----
    private static readonly Box[] LampPostShape = [B(6, 0, 6, 10, 2, 10, 1), B(7, 2, 7, 9, 9, 9, 1), B(5, 9, 5, 11, 10, 11, 1), B(5, 10, 5, 11, 15, 11), B(4, 15, 4, 12, 16, 12, 1)];
    private static readonly Box[] HangingShape = [B(7, 12, 7, 9, 16, 9, 1), B(4, 11, 4, 12, 12, 12, 1), B(5, 5, 5, 11, 11, 11), B(4, 4, 4, 12, 5, 12, 1), B(7, 2, 7, 9, 4, 9)];
    private static readonly Box[] BrazierShape = [B(3, 0, 3, 5, 6, 5, 1), B(11, 0, 3, 13, 6, 5, 1), B(3, 0, 11, 5, 6, 13, 1), B(11, 0, 11, 13, 6, 13, 1), B(2, 6, 2, 14, 9, 14, 1), B(3, 9, 3, 13, 11, 13), B(5, 11, 5, 11, 13, 11), B(7, 13, 7, 9, 15, 9)];
    private static readonly Box[] CandlesShape = [B(3, 0, 4, 6, 7, 7, 1), B(9, 0, 8, 12, 10, 11, 1), B(9, 0, 2, 11, 5, 4, 1), B(4, 7, 5, 5, 9, 6), B(10, 10, 9, 11, 12, 10), B(10, 5, 3, 11, 7, 4), B(2, 0, 2, 13, 1, 12, 2)];
    private static readonly Box[] SconceShape = [B(5, 3, 0, 11, 12, 1, 1), B(7, 5, 1, 9, 6, 5, 1), B(5, 6, 4, 11, 8, 10, 1), B(6, 8, 5, 10, 13, 9)];

    // ----- Nature -----
    private static readonly Box[] BoulderShape = [B(2, 0, 3, 13, 8, 14), B(4, 8, 5, 11, 11, 12), B(12, 0, 6, 15, 5, 11), B(3, 0, 1, 8, 4, 3)];
    private static readonly Box[] PebbleShape = [B(2, 0, 3, 6, 2, 7), B(9, 0, 2, 12, 1, 5), B(8, 0, 9, 14, 3, 14), B(3, 0, 11, 5, 1, 13)];
    private static readonly Box[] MushroomShape = [B(7, 0, 7, 9, 8, 9, 1), B(3, 8, 3, 13, 11, 13), B(5, 11, 5, 11, 13, 11), B(2, 0, 10, 3, 3, 11, 1), B(1, 3, 9, 5, 5, 12)];
    private static readonly Box[] EggShape = [B(5, 0, 5, 11, 1, 11), B(4, 1, 4, 12, 3, 12), B(3, 3, 3, 13, 8, 13), B(4, 8, 4, 12, 11, 12), B(5, 11, 5, 11, 13, 11), B(6, 13, 6, 10, 14, 10)];
    private static readonly Box[] CrystalShape = [B(6, 0, 6, 10, 13, 10), B(7, 13, 7, 9, 16, 9), B(2, 0, 8, 5, 8, 11), B(10, 0, 3, 13, 10, 6), B(11, 0, 10, 13, 5, 13)];
    private static readonly Box[] StalagmiteShape = [B(3, 0, 3, 13, 4, 13), B(5, 4, 5, 11, 9, 11), B(6, 9, 6, 10, 13, 10), B(7, 13, 7, 9, 16, 9)];
}
