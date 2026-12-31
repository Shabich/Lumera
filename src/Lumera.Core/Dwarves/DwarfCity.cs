namespace Lumera.Core;

/// <summary>Ce qui se fait à un endroit de la cité : miner, forger, vendre, dormir, admirer, se reposer.</summary>
public enum DwarfSpotKind { Mine, Forge, Etal, Maison, Monument, Repos }

/// <summary>Ce que vend un étal (Aucun ailleurs).</summary>
public enum DwarfGoods { Aucun, Minerais, Outils, Lampes, Vivres }

/// <summary>
/// Un lieu de la cité : <paramref name="Stand"/> est la case où se tient le Martelin (ses pieds),
/// <paramref name="Target"/> ce vers quoi il se tourne (la veine qu'il mine, l'enclume, le client, son lit).
/// </summary>
public readonly record struct DwarfSpot(DwarfSpotKind Kind, BlockPos Stand, BlockPos Target, DwarfGoods Goods = DwarfGoods.Aucun);

/// <summary>
/// Une voie fermée : les cases des rails, dans l'ordre ; la dernière rejoint la première.
/// Deux cases qui se suivent sont voisines, avec au plus un bloc d'écart en hauteur.
/// </summary>
public sealed record DwarfTrack(string Name, IReadOnlyList<BlockPos> Cells);

/// <summary>
/// Les Forgefonds, une cité des Martelins sous la terre. (X, Floor, Z) est le milieu de la grand-place
/// (Floor : le bloc du sol ; on marche à Floor + 1). Ground est le sol de la porte, en surface.
/// Une cité « Deep » (relief 8) n'a rien en surface : Ground est alors le sol le plus bas au-dessus d'elle.
/// </summary>
public sealed record DwarfCity(int X, int Floor, int Z, int Ground, IReadOnlyList<DwarfTrack> Tracks, IReadOnlyList<DwarfSpot> Spots)
{
    public const string Name = "Forgefonds";

    /// <summary>Vrai pour la cité cachée des mondes au relief 8 : ni porte, ni escalier.</summary>
    public bool Deep { get; init; }
    /// <summary>Les boyaux qui montent vers les grottes : leurs cases, à la hauteur des pieds.</summary>
    public IReadOnlyList<IReadOnlyList<BlockPos>> Burrows { get; init; } = [];
    /// <summary>Ce qui désigne la cité dans les sauvegardes et le marchandage.</summary>
    public int Key => unchecked(X * 31 + Z);

    /// <summary>Devant la porte colossale, en surface : on y arrive, tourné vers le nord.</summary>
    public BlockPos Gate => new(X, Ground + 1, Z + DwarfPlan.GateZ + 26);
    /// <summary>Le pied de l'escalier, à l'entrée de l'avenue des Ancêtres.</summary>
    public BlockPos Arrival => new(X, Floor + 1, Z + 86);
    /// <summary>Dans la cité elle-même (et non dans la roche ou les grottes autour) : pas de bêtes, air des forges.</summary>
    public bool Inside(double x, double y, double z) => Deep
        ? Math.Abs(x - X) <= 125 && z - Z >= -115 && z - Z <= 196 && y >= Floor - 34 && y <= Floor + 40
        : Contains(x, y, z);
    public IEnumerable<DwarfSpot> Of(DwarfSpotKind kind) => Spots.Where(s => s.Kind == kind);

    /// <summary>Vrai sous terre, dans l'emprise de la cité.</summary>
    public bool Contains(double x, double y, double z) => Deep
        ? Math.Abs(x - X) <= HiddenPlan.HalfWidth && z - Z >= HiddenPlan.NorthEdge && z - Z <= HiddenPlan.SouthEdge &&
          y >= Floor - 34 && y <= Floor + 52
        : Math.Abs(x - X) <= DwarfPlan.HalfWidth && z - Z >= DwarfPlan.North && z - Z <= DwarfPlan.South &&
        y >= Floor - 30 && y <= Floor + 50;
}

/// <summary>Où sont les cités, et ce qu'on y trouve.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>Le relief des mondes qui ont les Forgefonds.</summary>
    public const int DwarfRelief = 7;
    /// <summary>Le relief où la cité est entièrement cachée sous terre, avec sa société.</summary>
    public const int DeepDwarfRelief = 8;
    /// <summary>Pour les essais : le même monde sans aucune cité, pour comparer colonne par colonne.</summary>
    public bool WithoutDwarves { get; init; }
    private bool HasDwarves => Relief >= DwarfRelief && Options.Structures && !WithoutDwarves;
    private bool HasDeepDwarves => Relief >= DeepDwarfRelief && Options.Structures && !WithoutDwarves;
    private int CityCell => HasDeepDwarves ? HiddenPlan.Cell : DwarfCell;

    public const int DwarfCell = 896;
    private const int DwarfMargin = 150, DwarfTries = 24;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), DwarfCity?> _dwarves = new();

    private int DwarfIndex(int a) => (int)Math.Floor(a / (double)CityCell);

    /// <summary>La cité de cette grande région (896×896, ou 640×640 au relief 8 ; au plus une), ou null.</summary>
    public DwarfCity? DwarfCityIn(int cx, int cz) => HasDwarves ? _dwarves.GetOrAdd((cx, cz), c => HasDeepDwarves ? FindDeepCity(c.Item1, c.Item2) : FindDwarfCity(c.Item1, c.Item2)) : null;

    /// <summary>La cité la plus proche, jusqu'à quelques régions à la ronde.</summary>
    public DwarfCity? NearestDwarfCity(double x, double z, int cells = 2)
    {
        var (cx, cz) = (DwarfIndex((int)Math.Floor(x)), DwarfIndex((int)Math.Floor(z)));
        DwarfCity? best = null;
        var near = double.MaxValue;
        for (var j = -cells; j <= cells; j++)
        for (var i = -cells; i <= cells; i++)
            if (DwarfCityIn(cx + i, cz + j) is { } city && (city.X - x) * (city.X - x) + (city.Z - z) * (city.Z - z) is var d && d < near)
                (best, near) = (city, d);
        return best;
    }

    /// <summary>La cité sous laquelle (ou dans laquelle) se trouve ce point, ou null.</summary>
    public DwarfCity? DwarfCityAt(double x, double y, double z) =>
        DwarfCityIn(DwarfIndex((int)Math.Floor(x)), DwarfIndex((int)Math.Floor(z))) is { } city && city.Contains(x, y, z) ? city : null;

    /// <summary>Autour de la porte en surface : rien n'y pousse.</summary>
    private bool NearDwarfGate(int x, int z) =>
        !HasDeepDwarves && DwarfCityIn(DwarfIndex(x), DwarfIndex(z)) is { } c && Math.Abs(x - c.X) <= 32 && z - c.Z >= DwarfPlan.GateZ - 26 && z - c.Z <= DwarfPlan.South + 8;

    private DwarfCity? FindDwarfCity(int cx, int cz)
    {
        for (var i = 0; i < DwarfTries; i++)
        {
            var r = Noise.Hash(Seed + 500, cx, i, cz);
            const int Span = DwarfCell - 2 * DwarfMargin;
            var x = cx * DwarfCell + DwarfMargin + (int)(r % Span);
            var z = cz * DwarfCell + DwarfMargin + (int)((r >> 16) % Span);
            // Pas sous les pieds de ceux qui arrivent.
            if ((long)x * x + (long)z * z < 280 * 280) continue;
            if (DwarfGround(x, z) is not { } ground) continue;
            var (tracks, spots) = DwarfPlan.Places(x, DwarfPlan.Floor, z);
            return new DwarfCity(x, DwarfPlan.Floor, z, ground, tracks, spots);
        }
        return null;
    }

    /// <summary>La hauteur de la porte si le lieu convient : de la terre ferme partout, plate devant la porte.</summary>
    private int? DwarfGround(int x, int z)
    {
        var ground = HeightAt(x, z + DwarfPlan.GateZ);
        if (ground < WorldConst.SeaLevel + 4 || ground > 262) return null;
        foreach (var (dx, dz) in (ReadOnlySpan<(int, int)>)[(-16, 0), (16, 0), (0, 16), (0, -12), (-14, 26), (14, 26), (0, 30)])
        {
            var h = HeightAt(x + dx, z + DwarfPlan.GateZ + dz);
            if (Math.Abs(h - ground) > 9 || h < WorldConst.SeaLevel + 2) return null;
        }
        for (var dz = DwarfPlan.North; dz <= DwarfPlan.South; dz += 30)
        for (var dx = -DwarfPlan.HalfWidth; dx <= DwarfPlan.HalfWidth; dx += 29)
        {
            int px = x + dx, pz = z + dz;
            // La mer (et ses abysses) reste à distance ; les sanctuaires et l'Arbre-monde aussi.
            if (HeightAt(px, pz) < WorldConst.SeaLevel - 10 || NearShrine(px, pz, 24) ||
                Math.Abs(px - WorldTree.X) < 200 && Math.Abs(pz - WorldTree.Z) < 200) return null;
        }
        var gz = z + DwarfPlan.GateZ;
        if (Mist(x, gz) > 0.2 || Mist(x, gz + 28) > 0.2) return null;
        if (InVillage(x, gz) || InVillage(x, gz + 24) || Lake(x, gz) > 0.2 || Lake(x, gz + 24) > 0.2 || Canyon(x, gz) > 0.4 ||
            NearRuin(x, gz) || NearDeep(x, gz, 40)) return null;
        static int Cell(int a) => (int)Math.Floor(a / (double)RareCell);
        for (var rz = Cell(gz - 90); rz <= Cell(gz + 90); rz++)
        for (var rx = Cell(x - 90); rx <= Cell(x + 90); rx++)
            if (RareIn(rx, rz) is { } rare && Math.Abs(rare.X - x) < 90 && Math.Abs(rare.Z - gz) < 90) return null;
        return ground;
    }

    private void PlaceDwarfCity(Chunk chunk, int ox, int oz)
    {
        // La marge garde toute l'emprise dans sa région : une seule cité peut toucher ce chunk.
        if (!HasDwarves || DwarfCityIn(DwarfIndex(ox), DwarfIndex(oz)) is not { } city) return;
        if (city.Deep)
        {
            if (ox + 15 >= city.X - HiddenPlan.HalfWidth && ox <= city.X + HiddenPlan.HalfWidth &&
                oz + 15 >= city.Z + HiddenPlan.NorthEdge && oz <= city.Z + HiddenPlan.SouthEdge)
                new DwarfBuilder(this, chunk, ox, oz, city).Build();
            return;
        }
        if (ox + 15 < city.X - DwarfPlan.HalfWidth || ox > city.X + DwarfPlan.HalfWidth ||
            oz + 15 < city.Z + DwarfPlan.North || oz > city.Z + DwarfPlan.South) return;
        new DwarfBuilder(this, chunk, ox, oz, city).Build();
    }
}
