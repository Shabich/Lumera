using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>
/// Quelques lieux d'un monde (graine 2026), chargés à la demande : un monde neuf et un monde d'avant.
/// </summary>
public sealed class Places : IDisposable
{
    private const long Seed = 2026;
    private const int Sea = WorldConst.SeaLevel;

    private static readonly Dictionary<string, (int X, int Y, int Z)> Common = new()
    {
        ["Meadow"] = (-96, 195, -96), ["Jungle"] = (288, 215, -864), ["Canyon"] = (-576, 224, 384), ["Mist"] = (192, 203, -384),
        ["Lake"] = (-384, Sea, 192), ["Sea"] = (0, Sea, 0), ["HighSky"] = (-128, 320, -128), ["Cave"] = (-160, 42, -160),
        ["VillageKitsa"] = (-403, 201, 882), ["VillageNeli"] = (-581, 194, -63), ["VillageOrune"] = (-115, 212, -184),
        ["VillageAiran"] = (196, 400, -30), ["ShipPeche"] = (232, 195, -46),
    };
    private static readonly Dictionary<string, (int X, int Y, int Z)> Old = new(Common)
    {
        ["Corail"] = (-336, 166, 384), ["Varech"] = (-192, 164, 336), ["Coquilles"] = (-3120, 153, 480),
        ["Jardins"] = (1536, 163, 1584), ["Fosse"] = (-720, 140, 720), ["ShipMarchand"] = (-256, 195, 377), ["ShipPirate"] = (1684, 195, 1227),
    };
    private static readonly Dictionary<string, (int X, int Y, int Z)> New = new(Common)
    {
        ["Corail"] = (-288, 138, 384), ["Varech"] = (-144, 145, 144), ["Coquilles"] = (1056, 154, -1632),
        ["Jardins"] = (1536, 163, 1584), ["Fosse"] = (-192, 118, 192), ["ShipMarchand"] = (-534, 195, 587), ["ShipPirate"] = (1692, 195, 1228),
    };

    private readonly Dictionary<(bool, string), World> _worlds = [];
    private readonly List<string> _folders = [];

    public (World World, Presence Player) At(bool old, string name)
    {
        var (x, y, z) = (old ? Old : New)[name];
        if (!_worlds.TryGetValue((old, name), out var world))
        {
            var folder = Path.Combine(Path.GetTempPath(), $"lumera-lieux-{Guid.NewGuid():N}");
            _folders.Add(folder);
            world = new World(Seed, WorldStorage.OpenOrCreate(folder, Seed, newRelief: old ? 1 : TerrainGenerator.SeaRelief));
            var around = new List<ChunkPos>();
            for (var j = -5; j <= 5; j++)
            for (var i = -5; i <= 5; i++) around.Add(new ChunkPos((x >> 4) + i, (z >> 4) + j));
            foreach (var chunk in around.AsParallel().Select(world.Generator.Generate).ToList()) world.Insert(chunk);
            _worlds[(old, name)] = world;
        }
        return (world, new Presence(0, x + 0.5, y, z + 0.5, 0));
    }

    public void Dispose()
    {
        foreach (var folder in _folders)
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }
}

/// <summary>Toute créature modélisée : on la croise (les boss : LairTests), on l'entend, elle bouge et elle a sa fiche.</summary>
public sealed class CompletenessTests(Places places) : IClassFixture<Places>
{
    public static IEnumerable<object[]> All => Enum.GetValues<Species>().Select(s => new object[] { s });
    public static IEnumerable<object[]> Wild => Enum.GetValues<Species>().Where(CreatureSheet.IsWild).Select(s => new object[] { s });
    // Les boss attendent dans leur antre : voir LairTests. Les Martelins dans leur cité : voir DwarfFolkTests.
    public static IEnumerable<object[]> WildOldAndNew => Wild.Where(s => !Wildlife.IsBoss((Species)s[0]) && (Species)s[0] != Species.Martelin).SelectMany(s => new[] { new[] { s[0], false }, [s[0], true] });

    /// <summary>Là où un joueur irait la chercher.</summary>
    private static string[] Haunts(Species s)
    {
        if (s == Species.Scaphandrier) return ["Fosse", "Varech", "ShipMarchand"];
        if (Wildlife.Homes.TryGetValue(s, out var home))
            return home.Land == Land.Abyss ? Wildlife.ZonesOf(s).Select(z => z.ToString()).ToArray()
                : home.Land is Land.Sky ? ["Meadow", "Sea", "Lake"] : [home.Land.ToString()];
        return s switch
        {
            Species.CerfLanterne or Species.Pelotin or Species.Tortue => ["Meadow"],
            Species.FeeDragon or Species.Drake => ["Jungle", "Mist", "Meadow"],
            Species.Balancin or Species.Golem => ["Jungle"],
            Species.Fouisseur or Species.Basilic => ["Canyon"],
            Species.Rodeur or Species.Colosse => ["Cave"],
            Species.Kitsa => ["VillageKitsa", "ShipMarchand"],
            Species.Neli => ["VillageNeli", "ShipPeche"],
            Species.Orune => ["VillageOrune"],
            Species.Airan => ["VillageAiran"],
            Species.Cabri or Species.Dragon => ["Mist"],
            Species.Carpe => ["Lake"],
            Species.Plumet => ["HighSky"],
            Species.Ecumeur or Species.CapitaineEcumeur => ["ShipPirate"],
            Species.Orque or Species.Meduse or Species.Baleine or Species.Etincelle or Species.Hippocampe or
                Species.Aiguillette or Species.Requin or Species.Crabe => ["Sea"],
            _ => ["Meadow", "Jungle"], // les cauchemars de la nuit
        };
    }

    /// <summary>
    /// Des visites d'une minute (on repart ensuite, et le coin se repeuple) : chacune doit se montrer au moins
    /// deux fois en trente visites, sans quoi un joueur ne la verrait pratiquement jamais.
    /// </summary>
    [Theory, MemberData(nameof(WildOldAndNew))]
    public void OnLaCroiseDansUnMondeNeufCommeDansUnAncien(Species species, bool old)
    {
        var haunts = Haunts(species);
        var seen = 0;
        var night = Wildlife.IsShadow(species) && species is not (Species.Rodeur or Species.Colosse);
        for (var visit = 0; visit < 30 && seen < 2; visit++)
        {
            var (world, player) = places.At(old, haunts[visit % haunts.Length]);
            var life = new Wildlife(new Random(visit * 977 + (int)species));
            var here = false;
            for (var step = 0; step < 600 && !here; step++)
            {
                life.Update(world, [player], night || visit % 4 >= 2, 0.1);
                here = step % 20 == 0 && life.All.Any(c => c.Species == species);
            }
            if (here) seen++;
        }
        Assert.True(seen >= 2, $"{species} : vue {seen} fois ({(old ? "ancien monde" : "monde neuf")}, {string.Join("/", haunts)})");
    }

    [Theory, MemberData(nameof(All))]
    public void ElleASaVoixSesCrisDeDouleurEtDeMort(Species species)
    {
        var voice = Sounds.Voice(species);
        Assert.DoesNotContain(Enum.GetValues<Species>(), other => other != species && Sounds.Voice(other) == voice);
        for (var v = 0; v < Sounds.CallVariants; v++) Assert.Contains(Sounds.Call(species, v), sample => sample != 0);
        var family = Hits.Family(species);
        Assert.Contains(Sounds.Cry(family, false), sample => sample != 0);
        Assert.Contains(Sounds.Cry(family, true), sample => sample != 0);
    }

    private static float Change(Species s, Anim a, Anim? against)
    {
        var limbs = Creatures.Get(s).Pivots.Keys.ToList();
        var most = 0f;
        for (var i = 0; i < 100; i++)
        {
            var t = i * 0.05;
            var (b, u) = against is { } other ? (other, t) : (a, 0.0);
            most = Math.Max(most, Math.Abs(Creatures.Lift(s, a, t) - Creatures.Lift(s, b, u)) * 3);
            foreach (var limb in limbs)
            {
                var p = Creatures.Pose(s, limb, a, t);
                var q = Creatures.Pose(s, limb, b, u);
                most = Math.Max(most, Math.Abs(p.Pitch - q.Pitch) + Math.Abs(p.Yaw - q.Yaw) + Math.Abs(p.Roll - q.Roll));
            }
        }
        return most;
    }

    [Theory, MemberData(nameof(All))]
    public void ElleBougeAuReposEnAvancantEtEnFuyant(Species species)
    {
        var flies = Wildlife.Homes.TryGetValue(species, out var home) && home.Way == Motion.Fly ||
                    species is Species.Dragon or Species.Baleine or Species.Meduse or Species.Plumet;
        var move = flies ? Anim.Vol : Anim.Marche;
        foreach (var anim in (Anim[])[Anim.Repos, move, Anim.Fuite])
            Assert.True(Change(species, anim, null) > 0.1f, $"{species} figée : {anim}");
        Assert.True(Change(species, move, Anim.Repos) > 0.1f, $"{species} : avancer ne se distingue pas du repos");
    }

    [Theory, MemberData(nameof(All))]
    public void SaFicheEstComplete(Species species)
    {
        var sheet = CreatureSheet.Of(species);
        // Certaines ne bougent pas de leur rocher (vitesse nulle).
        Assert.True(sheet.Health > 0 && sheet.Walk >= 0 && sheet.Run >= sheet.Walk);
        Assert.All((string[])[sheet.Where, sheet.When, sheet.Behaviour, sheet.Loot], text => Assert.False(string.IsNullOrWhiteSpace(text)));
        var fights = !CreatureSheet.Legendaries.Contains(species) &&
                     (Wildlife.Monsters.ContainsKey(species) || Wildlife.Ripostes.ContainsKey(species) || Wildlife.IsBoss(species));
        Assert.Equal(fights, sheet.Damage > 0);
        Assert.Equal(7, sheet.Lines().Count);
    }

    [Fact]
    public void UnBancDePoissonsNeCouvrePasLesAutresVoix()
    {
        var chooser = new CallChooser(new Random(3));
        var near = Enumerable.Range(1, 40).Select(i => (i, Species.Aiguillette, 5.0)).Append((99, Species.Orque, 5.0)).ToList();
        var orcas = 0;
        for (var i = 0; i < 2000; i++)
            if (chooser.Update(1, near) is { Species: Species.Orque }) orcas++;
        Assert.True(orcas > 40, $"{orcas} appels seulement");
    }
}
