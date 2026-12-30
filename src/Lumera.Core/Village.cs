namespace Lumera.Core;

public enum Job { Cuisine, Tissage, Memoire, Maison }

public enum People { Kitsa, Neli, Orune, Airan }

/// <summary>Un nid : le centre de son plancher et le métier de son Kitsa.</summary>
public readonly record struct Nest(int X, int Y, int Z, Job Job);

/// <summary>Un village : kitsa autour d'un tronc colossal, ou nélis sur pilotis. Ses maisons varient.</summary>
public sealed record Village(int X, int Ground, int Z, IReadOnlyList<Nest> Nests, IReadOnlyList<BlockPos> Lanterns,
    People People = People.Kitsa)
{
    /// <summary>Le nid le plus proche de cet endroit.</summary>
    public Nest NestAt(double x, double z) => Nests.MinBy(n => (n.X - x) * (n.X - x) + (n.Z - z) * (n.Z - z));

    /// <summary>Ce que propose chaque métier : les mêmes règles que la fabrication.</summary>
    public static IReadOnlyList<Recipe> Offers(Job job, People people = People.Kitsa) => people == People.Neli ? Lake(job) : people == People.Orune ? Valley(job) : people == People.Airan ? Heights(job) : job switch
    {
        Job.Cuisine =>
        [
            new(Items.Ragout, 1, [(Items.Ble, 3)], Station.Hand),
            new(Items.Nectar, 1, [(Items.Baie, 4)], Station.Hand),
        ],
        Job.Tissage =>
        [
            new((int)Block.Liane, 3, [(Items.Duvet, 1)], Station.Hand),
            new(Items.Duvet, 1, [(Items.Nectar, 2)], Station.Hand),
            new(Arms.Fronde, 1, [(Items.Duvet, 3)], Station.Hand),
            new(Arms.Galet, 16, [(Items.Baie, 2)], Station.Hand),
        ],
        // La conteuse demande qu'on lui rapporte les lanternes perdues.
        Job.Memoire => [new(Items.Rappel, 2, [((int)Block.LanternePerdue, 3)], Station.Hand)],
        _ => [new((int)Block.Lanterne, 1, [((int)Block.TroncVoute, 4)], Station.Hand)],
    };

    /// <summary>Le peuple du ciel manque de pierre-plume et de nouvelles d'en bas.</summary>
    private static IReadOnlyList<Recipe> Heights(Job job) => job switch
    {
        // La cartographe veut des nouvelles du sol : des baies et du blé qui en viennent.
        Job.Memoire => [new(Items.Rappel, 3, [(Items.Baie, 12), (Items.Ble, 6)], Station.Hand)],
        // L'éleveur de montures.
        Job.Cuisine =>
        [
            new(Items.Nectar, 3, [(Items.Ble, 6)], Station.Hand),
            new(Items.Ragout, 2, [(Items.Poisson, 4)], Station.Hand),
        ],
        Job.Tissage => [new(Items.Duvet, 4, [((int)Block.Liane, 16)], Station.Hand), new(Arms.Volant, 1, [((int)Block.PierrePlume, 10)], Station.Hand)],
        _ => [new((int)Block.CristalAzur, 4, [((int)Block.PierrePlume, 8)], Station.Hand)],
    };

    /// <summary>Les géants demandent beaucoup, et rendent ce qui est long à obtenir.</summary>
    private static IReadOnlyList<Recipe> Valley(Job job) => job switch
    {
        // Jardiniers : la grande table et les semis.
        Job.Cuisine =>
        [
            new(Items.Ragout, 4, [(Items.Ble, 10)], Station.Hand),
            new(Items.Baie, 12, [(Items.Graines, 8)], Station.Hand),
        ],
        Job.Tissage => [new(Items.Graines, 12, [(Items.Ble, 4)], Station.Hand), new(Arms.Masse, 1, [((int)Block.Pierre, 40)], Station.Hand)],
        // L'ancien fait bâtir : de la pierre brute en quantité contre des blocs des anciens.
        Job.Memoire => [new((int)Block.Glyphe, 4, [((int)Block.Pierre, 48)], Station.Hand)],
        _ =>
        [
            new((int)Block.PierreSculptee, 16, [((int)Block.Pierre, 32)], Station.Hand),
            new((int)Block.PierreMoussue, 16, [((int)Block.Ardoise, 32)], Station.Hand),
        ],
    };

    private static IReadOnlyList<Recipe> Lake(Job job) => job switch
    {
        // Les pêcheurs et les herboristes.
        Job.Cuisine =>
        [
            new(Items.PoissonGrille, 2, [(Items.Poisson, 2)], Station.Hand),
            new(Items.Ragout, 1, [(Items.Poisson, 3)], Station.Hand),
        ],
        Job.Tissage =>
        [
            new(Items.Baume, 1, [((int)Block.HerbeLueur, 3)], Station.Hand),
            new(Items.Nectar, 1, [((int)Block.Roseau, 4)], Station.Hand),
        ],
        // La doyenne a besoin de filets neufs.
        Job.Memoire => [new((int)Block.Lunargent, 4, [(Items.Filet, 3)], Station.Hand)],
        _ => [new(Items.Filet, 1, [(Items.Poisson, 2)], Station.Hand), new(Arms.Sarbacane, 1, [(Items.Poisson, 3)], Station.Hand), new(Arms.Dard, 12, [(Items.Poisson, 1)], Station.Hand)],
    };
}

public sealed partial class TerrainGenerator
{
    private const int VillageCell = 256, VillageRadius = 27;

    /// <summary>Le village de cette case de 256×256, s'il y a là assez de jungle.</summary>
    public Village? VillageIn(int vx, int vz) =>
        // Un village au sol ne se bâtit pas sur un golem ou des ossements.
        VillageSite(vx, vz) is { } v && (v.People == People.Airan || !NearRare(v.X, v.Z, VillageRadius + 8)) ? v : null;

    private Village? VillageSite(int vx, int vz)
    {
        if (!Options.Structures) return null;
        var r = Noise.Hash(Seed + 40, vx, 0, vz);
        var x = vx * VillageCell + 44 + (int)(r % 168);
        var z = vz * VillageCell + 44 + (int)((r >> 12) % 168);
        var ground = HeightAt(x, z);
        if (LakeVillageAt(x, z, r) is { } lake) return lake;
        if (HighVillageAt(x, z, r) is { } high) return high;
        if (!IsJungle(x, z, ground) || !IsJungle(x + 18, z) || !IsJungle(x - 18, z) ||
            !IsJungle(x, z + 18) || !IsJungle(x, z - 18))
            return SkyVillageIn(vx, vz);

        var count = 4 + (int)((r >> 24) % 3);
        var turn = (r >> 27) % 16 / 16.0 * Math.Tau;
        var nests = new List<Nest>();
        for (var i = 0; i < count; i++)
        {
            var h = Noise.Hash(Seed + 41, x, i, z);
            var angle = turn + i * Math.Tau / count;
            var distance = 18 + (int)(h % 4);
            nests.Add(new Nest(x + (int)Math.Round(Math.Cos(angle) * distance), ground + 9 + (int)((h >> 4) % 4),
                z + (int)Math.Round(Math.Sin(angle) * distance), i < 3 ? (Job)i : Job.Maison));
        }
        // Cinq lanternes égarées dans la jungle alentour.
        var lanterns = new List<BlockPos>();
        for (var i = 0; i < 5; i++)
        {
            var h = Noise.Hash(Seed + 42, x, i, z);
            var angle = i * Math.Tau / 5 + h % 100 / 100.0;
            var distance = 27 + (int)((h >> 8) % 14);
            var lx = x + (int)Math.Round(Math.Cos(angle) * distance);
            var lz = z + (int)Math.Round(Math.Sin(angle) * distance);
            lanterns.Add(new BlockPos(lx, HeightAt(lx, lz) + 1, lz));
        }
        return new Village(x, ground, z, nests, lanterns);
    }


    private static int VillageIndex(int a) => (int)Math.Floor(a / (double)VillageCell);

    /// <summary>Vrai si un arbre colossal gênerait le village.</summary>
    private bool InVillage(int x, int z) =>
        VillageIn(VillageIndex(x), VillageIndex(z)) is { People: not People.Airan } v &&
        Math.Abs(x - v.X) < VillageRadius + 8 && Math.Abs(z - v.Z) < VillageRadius + 8;

    private void PlaceVillage(Chunk chunk, int ox, int oz)
    {
        // Lanternes comprises, un village tient dans sa case.
        if (VillageIn(VillageIndex(ox), VillageIndex(oz)) is not { } v) return;
        if (v.People == People.Airan)
        {
            PlaceSkyTowers(chunk, ox, oz, v);
            return;
        }
        if (v.People == People.Orune)
        {
            PlaceHalls(chunk, ox, oz, v);
            return;
        }
        if (v.People == People.Neli)
        {
            PlaceStilts(chunk, ox, oz, v);
            return;
        }
        PlaceTreeVillage(chunk, ox, oz, v);
    }
}
