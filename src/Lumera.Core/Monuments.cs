namespace Lumera.Core;

/// <summary>Toutes les constructions que le monde fait apparaître.</summary>
public enum MonumentKind
{
    VillageKitsa, VillageNeli, VillageOrune, VillageAiran, SanctuaireDorrun, ArbreMonde, Cimetiere, GolemMontagne,
    Temple, Colosse, CiteEngloutie, Observatoire, NidDragons, Mine, Bibliotheque, SanctuaireCristal, NidGuivre,
    Autel, NavireMarchand, BarquePeche, NaviresPirate, Portique, Borne, SanctuaireYshael, SanctuaireOume, SanctuaireSeil,
    StationAbysses, RefugeBulles, Galion, Barque, GrandMat, VoilierDuCiel, Nef,
}

/// <summary>Le paysage à la surface.</summary>
public enum Surface { Pres, Jungle, Canyon, Brume, Lac, Mer }

/// <summary>Une construction à un endroit du monde. <paramref name="Reach"/> : jusqu'où elle peut s'étendre.</summary>
public sealed record MonumentSite(MonumentKind Kind, int X, int Ground, int Z, int Reach, Action<Chunk, int, int>? Build, Ship? Ship = null);

/// <summary>
/// L'inventaire des constructions, pour la galerie. Il ne fait que lire le monde : rien ici ne change
/// ce qui est généré.
/// </summary>
public sealed partial class TerrainGenerator
{
    public Surface SurfaceAt(int x, int z)
    {
        var h = HeightAt(x, z);
        if (h > WorldConst.SeaLevel - 6 && Lake(x, z) > 0.5) return Surface.Lac;
        if (h <= WorldConst.SeaLevel + 1) return Surface.Mer;
        if (IsJungle(x, z, h)) return Surface.Jungle;
        if (Canyon(x, z) > 0.5) return Surface.Canyon;
        return Mist(x, z) > 0.5 ? Surface.Brume : Surface.Pres;
    }

    /// <summary>Toutes les constructions dont le centre tombe dans le carré [x0, x1[ × [z0, z1[.</summary>
    public IEnumerable<MonumentSite> MonumentSites(int x0, int z0, int x1, int z1)
    {
        IEnumerable<(int, int)> Cells(int size)
        {
            static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);
            for (var cz = Cell(z0, size); cz <= Cell(z1 - 1, size); cz++)
            for (var cx = Cell(x0, size); cx <= Cell(x1 - 1, size); cx++)
                yield return (cx, cz);
        }
        bool In(int x, int z) => x >= x0 && x < x1 && z >= z0 && z < z1;

        foreach (var (cx, cz) in Cells(VillageCell))
            if (VillageIn(cx, cz) is { } v && In(v.X, v.Z))
            {
                var kind = v.People switch
                {
                    People.Neli => MonumentKind.VillageNeli,
                    People.Orune => MonumentKind.VillageOrune,
                    People.Airan => MonumentKind.VillageAiran,
                    _ => MonumentKind.VillageKitsa,
                };
                yield return new(kind, v.X, v.Ground, v.Z, 64, PlaceVillage);
            }

        foreach (var (cx, cz) in Cells(ShrineCell))
            foreach (var plan in Plans)
                if (ShrineIn(cx, cz, plan.God) is { } s && In(s.X, s.Z))
                {
                    var kind = plan.God switch
                    {
                        God.Yshael => MonumentKind.SanctuaireYshael,
                        God.Oume => MonumentKind.SanctuaireOume,
                        God.Seil => MonumentKind.SanctuaireSeil,
                        _ => MonumentKind.SanctuaireDorrun,
                    };
                    var box = plan.Footprint;
                    var reach = Math.Max(Math.Max(-box.MinX, box.MaxX), Math.Max(-box.MinZ, box.MaxZ));
                    yield return new(kind, s.X, s.Ground, s.Z, reach, (chunk, ox, oz) =>
                    {
                        var ground = new int[256];
                        for (var i = 0; i < 256; i++) ground[i] = HeightAt(ox + (i & 15), oz + (i >> 4));
                        PlaceShrine(plan, s, chunk, ox, oz, ground);
                    });
                }

        if (Options.Structures && In(WorldTree.X, WorldTree.Z))
        {
            var tree = WorldTree;
            yield return new(MonumentKind.ArbreMonde, tree.X, tree.Ground, tree.Z, WorldTreeReach,
                (chunk, ox, oz) => BuildWorldTree(chunk, ox, oz, tree));
        }

        foreach (var (cx, cz) in Cells(RareCell))
            if (RareIn(cx, cz) is { } p && In(p.X, p.Z))
                yield return p.Kind == RareKind.Cimetiere
                    ? new(MonumentKind.Cimetiere, p.X, p.Ground, p.Z, RareReach, (chunk, ox, oz) => WhaleGraveyard(chunk, ox, oz, p))
                    : new(MonumentKind.GolemMontagne, p.X, p.Ground, p.Z, RareReach, (chunk, ox, oz) => SleepingGolem(chunk, ox, oz, p));

        foreach (var (cx, cz) in Cells(RuinCell))
            if (RuinIn(cx, cz) is { } ruin && In(ruin.X, ruin.Z))
                yield return ruin.Kind switch
                {
                    RuinKind.Temple => new(MonumentKind.Temple, ruin.X, ruin.Ground, ruin.Z, 24, (chunk, ox, oz) => Temple(chunk, ox, oz, ruin)),
                    RuinKind.Statue => new(MonumentKind.Colosse, ruin.X, ruin.Ground, ruin.Z, 32, (chunk, ox, oz) => Statue(chunk, ox, oz, ruin)),
                    _ => new(MonumentKind.CiteEngloutie, ruin.X, ruin.Ground, ruin.Z, 24, (chunk, ox, oz) => SunkenCity(chunk, ox, oz, ruin)),
                };

        foreach (var (cx, cz) in Cells(IslandCell))
        {
            if (IslandIn(cx, cz) is not { } island || !In(island.X, island.Z)) continue;
            if (ObservatoryOn(island) is { } ruin)
                yield return new(MonumentKind.Observatoire, ruin.X, ruin.Ground, ruin.Z, 16, (chunk, ox, oz) => Observatory(chunk, ox, oz, ruin, island));
            if (DragonNestOn(island) is { } nest)
                yield return new(MonumentKind.NidDragons, nest.X, nest.Y, nest.Z, NestReach, (chunk, ox, oz) => SkyNest(chunk, ox, oz, island, nest));
        }

        foreach (var (cx, cz) in Cells(DeepCell))
        {
            if (DeepIn(cx, cz) is not { } p || !In(p.X, p.Z)) continue;
            yield return p.Kind switch
            {
                DeepKind.Mine => new(MonumentKind.Mine, p.X, p.Ground, p.Z, 48, (chunk, ox, oz) => Mine(chunk, ox, oz, p)),
                DeepKind.Bibliotheque => new(MonumentKind.Bibliotheque, p.X, p.Ground, p.Z, 48, (chunk, ox, oz) => Library(chunk, ox, oz, p)),
                DeepKind.Sanctuaire => new(MonumentKind.SanctuaireCristal, p.X, p.Ground, p.Z, 48, (chunk, ox, oz) => CrystalShrine(chunk, ox, oz, p)),
                _ => new(MonumentKind.NidGuivre, p.X, p.Ground, p.Z, 48, (chunk, ox, oz) => WyvernNest(chunk, ox, oz, p)),
            };
        }

        if (Options.Structures)
            foreach (var (cx, cz) in Cells(AltarCell))
                if (AltarIn(cx, cz) is { } altar && In(altar.X, altar.Z))
                    yield return new(MonumentKind.Autel, altar.X, altar.Y - 1, altar.Z, 1, (chunk, ox, oz) =>
                    {
                        if (altar.Chunk == chunk.Pos) PlaceAltar(chunk);
                    });

        foreach (var (cx, cz) in Cells(ShipCell))
            if (ShipIn(cx, cz) is { } ship && In(ship.X, ship.Z))
            {
                var kind = ship.Kind switch
                {
                    ShipKind.Marchand => MonumentKind.NavireMarchand,
                    ShipKind.Peche => MonumentKind.BarquePeche,
                    _ => MonumentKind.NaviresPirate,
                };
                yield return new(kind, ship.X, WorldConst.SeaLevel, ship.Z, 0, null, ship);
            }

        if (HasAbysses)
        {
            // Une construction des fonds se rebâtit telle qu'elle est dans le monde, sans la mer autour.
            foreach (var (cx, cz) in Cells(StationCell))
                if (StationIn(cx, cz) is { } s && In(s.X, s.Z))
                    yield return new(MonumentKind.StationAbysses, s.X, s.Floor, s.Z, 20, PlaceAirWorks);
            foreach (var (cx, cz) in Cells(RefugeCell))
                if (RefugeIn(cx, cz) is { } f && In(f.X, f.Z))
                    yield return new(MonumentKind.RefugeBulles, f.X, f.Floor, f.Z, 6, PlaceAirWorks);
            foreach (var (cx, cz) in Cells(WreckCell))
                if (WreckIn(cx, cz) is { } w && In(w.X, w.Z))
                {
                    var kind = w.Kind switch
                    {
                        WreckKind.Galion => MonumentKind.Galion,
                        WreckKind.Barque => MonumentKind.Barque,
                        WreckKind.GrandMat => MonumentKind.GrandMat,
                        WreckKind.Ciel => MonumentKind.VoilierDuCiel,
                        _ => MonumentKind.Nef,
                    };
                    yield return new(kind, w.X, w.Floor, w.Z, Wreck.Reach, PlaceWrecks);
                }
        }

        if (Options.Structures)
            foreach (var (cx, cz) in Cells(StoneCell))
                if (LakeStoneIn(cx, cz) is { } stone && In(stone.X, stone.Z))
                    yield return new(stone.Roll % 5 == 0 ? MonumentKind.Portique : MonumentKind.Borne,
                        stone.X, HeightAt(stone.X, stone.Z), stone.Z, 8, PlaceLakeStones);
    }

    /// <summary>
    /// Les blocs de cette construction seule, bâtie dans des morceaux de monde vides (l'air creusé n'est
    /// pas compté). Pour le sanctuaire, la montagne bâtie en fait partie.
    /// </summary>
    public Dictionary<BlockPos, Block> Blueprint(MonumentSite site)
    {
        var blocks = new Dictionary<BlockPos, Block>();
        if (site.Ship is { } ship)
        {
            var hull = ShipHull.Of(ship);
            for (var y = ShipHull.MinY; y <= ShipHull.MaxY; y++)
            for (var v = ShipHull.MinV; v <= ShipHull.MaxV; v++)
            for (var u = ShipHull.MinU; u <= ShipHull.MaxU; u++)
                if (hull.Get(u, y, v) is var b and not Block.Air)
                    blocks[new(u, y, v)] = b;
            return blocks;
        }
        if (site.Build is not { } build) return blocks;
        // Les portiques et les bornes sont petits et serrés : on ne garde que les blocs proches du centre.
        var near = site.Kind is MonumentKind.Portique or MonumentKind.Borne ? site.Reach - 2 : site.Reach;
        for (var cz = (site.Z - site.Reach) >> 4; cz <= (site.Z + site.Reach) >> 4; cz++)
        for (var cx = (site.X - site.Reach) >> 4; cx <= (site.X + site.Reach) >> 4; cx++)
        {
            var chunk = new Chunk(new ChunkPos(cx, cz));
            chunk.SetGround(new int[256]);
            build(chunk, cx * 16, cz * 16);
            for (var y = 0; y < WorldConst.Height; y++)
            {
                if ((y & 15) == 0 && chunk.Section(y >> 4).IsEmpty) { y += 15; continue; }
                for (var z = 0; z < 16; z++)
                for (var x = 0; x < 16; x++)
                {
                    var b = chunk.Get(x, y, z);
                    // Les lanternes égarées dans la jungle ne font pas partie du village.
                    if (b is Block.Air or Block.LanternePerdue) continue;
                    int wx = cx * 16 + x, wz = cz * 16 + z;
                    if (Math.Abs(wx - site.X) <= near && Math.Abs(wz - site.Z) <= near) blocks[new(wx, y, wz)] = b;
                }
            }
        }
        return blocks;
    }
}
