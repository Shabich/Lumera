using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class VillageTests
{
    private static Village Find(TerrainGenerator g) =>
        Enumerable.Range(-12, 25).SelectMany(z => Enumerable.Range(-12, 25).Select(x => g.VillageIn(x, z))).First(v => v?.People == People.Kitsa)!;

    [Fact]
    public void UnVillageAsesNidsSesPasserellesEtSesLanternes()
    {
        var generator = new TerrainGenerator(1);
        var v = Find(generator);
        var world = new World(1);
        Block At(int x, int y, int z)
        {
            var p = new BlockPos(x, y, z);
            return world.Create(p.Chunk).Get(x & 15, y, z & 15);
        }
        Assert.InRange(v.Nests.Count, 4, 6);
        Assert.True(LightField.Emission(At(v.Nests[0].X, v.Nests[0].Y + 4, v.Nests[0].Z)) > 0);
        Assert.All(v.Lanterns, l => Assert.Equal(Block.LanternePerdue, At(l.X, l.Y, l.Z)));

        // De la place à chaque pavillon, on marche sur un sol sans marche de plus d'un demi-bloc.
        double? Top(int x, int y, int z) => Blocks.IsSolid(At(x, y, z)) ? y + Blocks.BoxesOf(At(x, y, z)).Max(b => b.Y1) : null;
        foreach (var nest in v.Nests)
        {
            double dx = nest.X - v.X, dz = nest.Z - v.Z, length = Math.Sqrt(dx * dx + dz * dz);
            var rim = length - 4.5 / Math.Max(Math.Abs(dx / length), Math.Abs(dz / length));
            var previous = v.Ground + 10.0;
            for (var s = 8.5; s <= rim; s += 0.5)
            {
                var x = (int)Math.Round(v.X + dx / length * s);
                var z = (int)Math.Round(v.Z + dz / length * s);
                var top = double.MinValue;
                for (var y = v.Ground + 18; y > v.Ground + 5 && top == double.MinValue; y--)
                    if (Top(x, y, z) is { } t && !Blocks.IsSolid(At(x, y + 1, z)) && t <= previous + 0.51)
                        top = t;
                Assert.True(Math.Abs(top - previous) <= 0.51, $"nid {nest.Job} à {s} : {previous} puis {top}");
                previous = top;
            }
        }
    }

    [Fact]
    public void LesKitsasViventAuVillageEtLaConteuseRecompense()
    {
        var world = new World(1);
        var v = Find(world.Generator);
        for (var cz = (v.Z - 40) >> 4; cz <= (v.Z + 40) >> 4; cz++)
        for (var cx = (v.X - 40) >> 4; cx <= (v.X + 40) >> 4; cx++)
            world.Insert(world.Create(new ChunkPos(cx, cz)));
        var wild = new Wildlife(new Random(1));
        var player = new Presence(0, v.X, v.Ground + 10, v.Z, 0);
        for (var i = 0; i < 600; i++) wild.Update(world, [player], false, 0.05);
        var kitsas = wild.All.Where(c => c.Species == Species.Kitsa).ToList();
        Assert.Equal(v.Nests.Count, kitsas.Count);
        Assert.All(kitsas, k => Assert.True(k.Y > v.Ground + 5, $"tombé à {k.Y}"));

        var bag = new Bag();
        var offer = Village.Offers(Job.Memoire)[0];
        bag.Add((int)Block.LanternePerdue, 3);
        Assert.True(bag.Craft(offer, _ => false));
        Assert.Equal(2, bag.Count(Items.Rappel));
    }

    [Fact]
    public void LesNelisViventSurPilotis()
    {
        var world = new World(1);
        var v = Enumerable.Range(-12, 25).SelectMany(z => Enumerable.Range(-12, 25).Select(x => world.Generator.VillageIn(x, z)))
            .First(v => v?.People == People.Neli)!;
        for (var cz = (v.Z - 40) >> 4; cz <= (v.Z + 40) >> 4; cz++)
        for (var cx = (v.X - 40) >> 4; cx <= (v.X + 40) >> 4; cx++)
            world.Insert(world.Create(new ChunkPos(cx, cz)));
        Assert.True(Blocks.IsSolid(world.Peek(new BlockPos(v.X + 1, WorldConst.SeaLevel + 1, v.Z))!.Value));
        var wild = new Wildlife(new Random(1));
        var player = new Presence(0, v.X, WorldConst.SeaLevel + 2, v.Z, 0);
        for (var i = 0; i < 600; i++) wild.Update(world, [player], false, 0.05);
        var people = wild.All.Where(c => c.Species == Species.Neli).ToList();
        Assert.Equal(v.Nests.Count, people.Count);
        Assert.All(people, p => Assert.True(p.Y >= WorldConst.SeaLevel + 1.9, $"tombé à {p.Y}"));
        Assert.NotEmpty(Village.Offers(Job.Memoire, People.Neli));
    }
}
