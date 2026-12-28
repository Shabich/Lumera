namespace Lumera.Core;

public sealed record Recipe(int Result, int Count, (int Item, int Count)[] Needs, bool Workbench);

public static class Recipes
{
    public static readonly IReadOnlyList<Recipe> List =
    [
        new((int)Block.Planches, 4, [((int)Block.Tronc, 1)], false),
        new(Items.Baton, 4, [((int)Block.Planches, 2)], false),
        new((int)Block.Etabli, 1, [((int)Block.Planches, 4)], false),
        new(Items.PiocheBois, 1, [((int)Block.Planches, 3), (Items.Baton, 2)], true),
        new(Items.HacheBois, 1, [((int)Block.Planches, 3), (Items.Baton, 2)], true),
        new(Items.PiochePierre, 1, [((int)Block.Pierre, 3), (Items.Baton, 2)], true),
        new(Items.HachePierre, 1, [((int)Block.Pierre, 3), (Items.Baton, 2)], true),
        new(Items.PiocheLunargent, 1, [((int)Block.Lunargent, 3), (Items.Baton, 2)], true),
        new((int)Block.Lanterne, 2, [((int)Block.Planches, 4), ((int)Block.AmbreBraise, 1)], true),
    ];
}
