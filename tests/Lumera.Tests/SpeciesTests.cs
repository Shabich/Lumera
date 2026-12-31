using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Chaque espèce, une par une : elle vit, on la frappe, elle réagit, elle meurt et laisse son butin.</summary>
public sealed class SpeciesTests
{
    public static IEnumerable<object[]> All => Enum.GetValues<Species>().Select(s => new object[] { s });

    private static readonly Species[] Swimmers =
        [Species.Orque, Species.Carpe, Species.Etincelle, Species.Hippocampe, Species.Aiguillette, Species.Requin, Species.Crabe,
         Species.RaieManteau, Species.PieuvrePeintre, Species.MureneRuban, Species.TortueMarine, Species.DauphinComete,
         Species.PoissonAbysses, Species.HomardForteresse, Species.Axolotl, Species.Leviathan];
    private static readonly Species[] Floaters = [Species.CygneLune, Species.LoutrePerle, Species.HeronRoseau];
    private static readonly Species[] Flyers =
        [Species.Dragon, Species.Baleine, Species.Meduse, Species.Plumet, Species.PapillonVitrail, Species.ToucanLanterne,
         Species.SerpentPlumes, Species.VautourVoile, Species.AigleTonnerre, Species.Libellule, Species.RaieNuages,
         Species.ColibriPrisme, Species.LionAile, Species.Ballonneau, Species.Phenix, Species.ChauveSouris, Species.FeuFollet, Species.HarpieOrage, Species.LeviathanNuages];

    private const int Ground = 300, Sea = WorldConst.SeaLevel;

    /// <summary>Un grand sol de pierre nue ; « water » : un bassin profond à la place, jusqu'au niveau de la mer.</summary>
    internal static World Stage(bool water = false)
    {
        var world = new World(1);
        for (var cz = -2; cz <= 2; cz++)
        for (var cx = -2; cx <= 2; cx++)
        {
            var chunk = world.GetOrCreate(new ChunkPos(cx, cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (!water) chunk.Set(x, Ground - 1, z, Block.Pierre);
                else
                    for (var y = 1; y < Sea + 30; y++)
                        chunk.Set(x, y, z, y <= Sea - 8 ? Block.Pierre : y <= Sea ? Block.Eau : Block.Air);
        }
        return world;
    }

    private static bool Finite(Creature c) => double.IsFinite(c.X) && double.IsFinite(c.Y) && double.IsFinite(c.Z) && float.IsFinite(c.Yaw);

    [Theory, MemberData(nameof(All))]
    public void ElleSeDeplaceSansSEnfoncerNiFlotterMemeFrappee(Species species)
    {
        var wet = Swimmers.Contains(species) || Floaters.Contains(species);
        var world = Stage(wet);
        var life = new Wildlife(new Random(7));
        double feet = wet ? Sea + 1 : Ground;
        var at = Floaters.Contains(species) ? Sea + 0.6 : wet ? Sea - 4.0 : Flyers.Contains(species) ? Ground + 6.0 : Ground;
        var beast = life.Add(species, 8.5, at, 8.5);
        var player = new Presence(0, 0.5, feet, 8.5, 0);

        void Run(int steps, Action<int>? check = null)
        {
            for (var i = 0; i < steps; i++)
            {
                life.Update(world, [player], false, 0.1);
                if (!life.All.Contains(beast)) return;
                Assert.True(Finite(beast), $"{species} : position invalide");
                var here = world.Peek(new BlockPos((int)Math.Floor(beast.X), (int)Math.Floor(beast.Y + 0.1), (int)Math.Floor(beast.Z)));
                // Le monde d'essai ne change pas le relief : ceux du fond suivent celui du générateur.
                if (Wildlife.Homes.TryGetValue(species, out var home) && home.Way == Motion.Seabed || species == Species.Crabe) continue;
                // Le dragon carmin se pose à la hauteur du relief du générateur, absent de ce monde d'essai.
                if (species is Species.Dragon or Species.GolemMontagne) continue;
                Assert.False(here is { } b && Blocks.IsSolid(b), $"{species} dans la roche en {beast.X:F1};{beast.Y:F1};{beast.Z:F1}");
                check?.Invoke(i);
            }
        }

        void Placed()
        {
            if (!life.All.Contains(beast) || species == Species.GolemMontagne) return;
            if (Floaters.Contains(species)) Assert.InRange(beast.Y, Sea - 0.5, Sea + 1.5);
            else if (wet) Assert.InRange(beast.Y, Sea - 9.0, Sea + 1.5);
            else if (!Flyers.Contains(species) && species != Species.FeeDragon && !CompanionData.IsMount(species))
                Assert.InRange(beast.Y, Ground - 0.01, Ground + 1.01);
            else Assert.InRange(beast.Y, Ground - 0.01, 360);
        }

        Run(150);
        Placed();
        life.Interact(beast.Id, Wildlife.Strike(0), player);
        Run(150);
        Placed();
    }

    [Theory, MemberData(nameof(All))]
    public void ElleSeVaincEtLaisseCeQueDitSaTable(Species species)
    {
        // On ne lève pas la main sur un Martelin (voir DwarfFolkTests).
        if (species == Species.Martelin) return;
        // Les légendaires ne disparaissent pas : voir LegendTests.
        if (Creatures.IsLegend(species)) return;
        var life = new Wildlife(new Random(11));
        var beast = life.Add(species, 0, 300, 0);
        var table = Wildlife.Table(species).Select(l => l.Item).ToHashSet();
        Interaction last = default;
        for (var i = 0; i < Wildlife.Health(species) && life.All.Contains(beast); i++) last = life.Interact(beast.Id, Wildlife.Strike(Items.HachePierre));
        Assert.Empty(life.All);
        Assert.NotNull(last.Loot);
        Assert.All(last.Loot!, l => Assert.Contains(l.Item, table));
        Assert.True(life.TakeBlows()[^1].Died);
    }

    [Theory, MemberData(nameof(All))]
    public void SonCadeauEtSonApprivoisementSontCoherents(Species species)
    {
        if (Wildlife.Gifts.TryGetValue(species, out var gift))
        {
            var life = new Wildlife(new Random(1));
            var beast = life.Add(species, 0, 300, 0);
            Assert.True(life.Interact(beast.Id, gift.Want).Count > 0, $"{species} ne donne rien");
        }
        if (!CompanionData.IsMount(species)) return;
        Assert.True(Items.IsKnown(CompanionData.FavoriteFood(species)));
        // L'épreuve réussie : la bête sauvage disparaît, y compris quand la demande vient d'un invité.
        var wild = new Wildlife(new Random(1));
        var mount = wild.Add(species, 0, 300, 0);
        wild.Interact(mount.Id, Wildlife.TameGesture);
        Assert.Empty(wild.All);
    }

    [Theory, MemberData(nameof(All))]
    public void SonTirPartDeSaTete(Species species)
    {
        var life = new Wildlife(new Random(1));
        var beast = life.Add(species, 0, 300, 0);
        var shoots = Wildlife.Monsters.GetValueOrDefault(species) is { Tactic: Tactic.Shoot } ||
                     Wildlife.Ripostes.GetValueOrDefault(species) is { Tactic: Tactic.Shoot };
        if (!shoots) return;
        beast.Anim = Wildlife.IsMonster(species) ? Anim.Curieux : Anim.Riposte;
        Assert.NotNull(Wildlife.Shooting(beast));
        var muzzle = Wildlife.Muzzle(beast);
        var (half, _, top) = Wildlife.Hitbox(species);
        // Le grand dragon a la tête loin devant sa boîte de visée : le tir sort de son mufle.
        if (species == Species.Dragon)
        {
            var model = Creatures.Get(species);
            var snout = new System.Numerics.Vector3(0, 22, -20);
            for (Limb? l = Limb.Skull; l is { } limb; l = Creatures.Parent(limb))
            {
                var pose = Creatures.Pose(species, limb, Anim.Riposte, 0);
                var turn = System.Numerics.Quaternion.CreateFromYawPitchRoll(pose.Yaw, pose.Pitch, pose.Roll);
                snout = System.Numerics.Vector3.Transform(snout - model.Pivots[limb], turn) + model.Pivots[limb];
            }
            var from = new System.Numerics.Vector3((float)muzzle.X, (float)(muzzle.Y - beast.Y), (float)muzzle.Z);
            var turned = System.Numerics.Vector3.Transform(snout, System.Numerics.Quaternion.CreateFromYawPitchRoll(beast.Yaw, 0, 0));
            Assert.InRange(System.Numerics.Vector3.Distance(from, turned), 0, 3);
            return;
        }
        Assert.InRange(muzzle.Y - beast.Y, 0.3, top);
        Assert.InRange(Math.Sqrt(muzzle.X * muzzle.X + muzzle.Z * muzzle.Z), 0, half + 0.01);
    }

    [Theory, MemberData(nameof(All))]
    public void SiElleAttaqueOnLeVoit(Species species)
    {
        var anim = Wildlife.Monsters.ContainsKey(species) ? Anim.Curieux : Anim.Riposte;
        if (anim == Anim.Riposte && !Wildlife.Ripostes.ContainsKey(species)) return;
        var limbs = Creatures.Get(species).Pivots.Keys.ToList();
        var moves = Enumerable.Range(0, 40).Any(i =>
        {
            var t = i * 0.1;
            return Math.Abs(Creatures.Lift(species, anim, t) - Creatures.Lift(species, Anim.Repos, t)) > 0.05f ||
                   limbs.Any(l => Math.Abs(Creatures.Pose(species, l, anim, t).Pitch - Creatures.Pose(species, l, Anim.Repos, t).Pitch) +
                                  Math.Abs(Creatures.Pose(species, l, anim, t).Yaw - Creatures.Pose(species, l, Anim.Repos, t).Yaw) +
                                  Math.Abs(Creatures.Pose(species, l, anim, t).Roll - Creatures.Pose(species, l, Anim.Repos, t).Roll) > 0.25f);
        });
        Assert.True(moves, $"{species} attaque sans bouger");
    }

    private static ShotFate Fire(Func<BlockPos, Block?> blocks, double px, double pz)
    {
        var shot = MonsterShot.Aim((0.5, 301.5, 0.5), (8.5, 301.1, 0.5));
        var fate = ShotFate.Flying;
        while (fate == ShotFate.Flying) fate = shot.Fly(blocks, px, 300, pz, 1.0 / 30);
        return fate;
    }

    [Fact]
    public void UnTirToucheQuiRestePlante() => Assert.Equal(ShotFate.Hit, Fire(_ => Block.Air, 8.5, 0.5));

    [Fact]
    public void UnPasDeCoteEviteLeTir() => Assert.Equal(ShotFate.Gone, Fire(_ => Block.Air, 8.5, 2.5));

    [Fact]
    public void UnMurArreteLeTir() => Assert.Equal(ShotFate.Gone, Fire(p => p.X == 4 ? Block.Pierre : Block.Air, 8.5, 0.5));

    [Fact]
    public void UnMurCacheAussiDuContact()
    {
        var life = new Wildlife(new Random(1));
        var beast = life.Add(Species.GorilleMousse, 0.5, 300, 0.5);
        Assert.True(Wildlife.Sees(_ => Block.Air, beast, 4.5, 300, 0.5));
        Assert.False(Wildlife.Sees(p => p.X == 2 ? Block.Pierre : Block.Air, beast, 4.5, 300, 0.5));
    }

    [Theory]
    [InlineData(Species.Pelotin)]
    [InlineData(Species.Tortue)]
    [InlineData(Species.Golem)]
    [InlineData(Species.OursRuche)]
    [InlineData(Species.Rodeur)]
    public void SansRienSousLesPattesElleRedescend(Species species)
    {
        var world = Stage();
        var life = new Wildlife(new Random(1));
        var beast = life.Add(species, 8.5, Ground + 9, 8.5);
        for (var i = 0; i < 30; i++) life.Update(world, [new Presence(0, 0.5, Ground, 8.5, 0)], false, 0.1);
        Assert.InRange(beast.Y, Ground - 0.01, Ground + 1.01);
    }

    [Theory]
    [InlineData(Species.Baleine)]
    [InlineData(Species.Dragon)]
    [InlineData(Species.TortueMontagne)]
    public void UnGeantSAffaisseSansSeCoucherSurLeFlanc(Species species)
    {
        var fall = Hits.FallOf(species, false, false);
        Assert.Equal(Fall.Slump, fall);
        var (half, _, top) = Wildlife.Hitbox(species);
        Assert.InRange(MathF.Abs(Hits.Pose(fall, Hits.DeathSeconds, 1, half, top).Roll), 0, 0.3f);
    }

    [Theory]
    [InlineData(Species.LoupGivre)]
    [InlineData(Species.PanthereLiane)]
    public void UnChasseurDeNuitFrappeDeJourSeDefend(Species species)
    {
        var world = Stage();
        var life = new Wildlife(new Random(1));
        var beast = life.Add(species, 6.5, Ground, 0.5);
        var player = new Presence(0, 0.5, Ground, 0.5, 0);
        life.Interact(beast.Id, Wildlife.Strike(0), player);
        var attacked = false;
        for (var i = 0; i < 100; i++)
        {
            life.Update(world, [player], false, 0.1);
            attacked |= Wildlife.Assails(beast, player.X, player.Y, player.Z, out _);
        }
        Assert.True(attacked);
    }
}
