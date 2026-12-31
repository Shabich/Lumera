using System.Numerics;
using System.Security.Cryptography;
using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class GenerationTests
{
    [Fact]
    public void MemeGraineMemeMonde()
    {
        var a = new TerrainGenerator(42).Generate(new ChunkPos(3, -7));
        var b = new TerrainGenerator(42).Generate(new ChunkPos(3, -7));
        Assert.Equal(ChunkCodec.Encode(a), ChunkCodec.Encode(b));
    }

    [Fact]
    public void GraineDifferenteMondeDifferent()
    {
        var a = new TerrainGenerator(42).Generate(new ChunkPos(0, 0));
        var b = new TerrainGenerator(43).Generate(new ChunkPos(0, 0));
        Assert.NotEqual(ChunkCodec.Encode(a), ChunkCodec.Encode(b));
    }

    [Fact]
    public void LeTerrainGenereNEstPasUneModification()
    {
        var chunk = new TerrainGenerator(1).Generate(new ChunkPos(0, 0));
        Assert.Equal(0, chunk.ModifiedUtcMs);
        Assert.Equal(Block.CoeurDuMonde, chunk.Get(0, 0, 0));
    }

    [Fact]
    public void LeCielVideNeCoutePresqueRien()
    {
        var chunk = new TerrainGenerator(1).Generate(new ChunkPos(0, 0));
        Assert.True(chunk.Section(WorldConst.SectionCount - 1).IsEmpty);
    }

    [Fact]
    public void LApparitionEstSurLaTerreFerme()
    {
        var generator = new TerrainGenerator(2024);
        var spawn = generator.FindSpawn();
        Assert.True(spawn.Y > WorldConst.SeaLevel);
    }

    /// <summary>
    /// Empreinte de référence du terrain. Elle doit être identique sur Mac, Windows et Linux.
    /// Si elle change, le terrain déjà exploré ne correspondrait plus : c'est une rupture à traiter.
    /// </summary>
    [Fact]
    public void EmpreinteDeReference()
    {
        var generator = new TerrainGenerator(123456789);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var blocks = new byte[1];
        foreach (var pos in new ChunkPos[] { new(0, 0), new(-5, 12), new(400, -300) })
        {
            var chunk = generator.Generate(pos);
            for (var y = 0; y < WorldConst.Height; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                blocks[0] = (byte)chunk.Get(x, y, z);
                hash.AppendData(blocks);
            }
        }
        Assert.Equal("79ACD95A191EFF646F01630691EC5277B73EF52B2135CB96F6A4678F7AA30ABC", Convert.ToHexString(hash.GetHashAndReset()));
    }
}

public class EditingTests
{
    [Fact]
    public void CasserEtPoserDatentLeChunk()
    {
        long now = 1000;
        var world = new World(1, utcNowMs: () => now);
        var p = new BlockPos(5, 400, 5);
        Assert.True(world.Place(p, Block.Planches));
        Assert.Equal(1000, world.GetOrCreate(p.Chunk).ModifiedUtcMs);
        now = 500; // horloge corrigée en arrière
        Assert.True(world.Break(p));
        Assert.Equal(1001, world.GetOrCreate(p.Chunk).ModifiedUtcMs);
    }

    [Fact]
    public void LeCoeurDuMondeEstIncassable()
    {
        var world = new World(1);
        Assert.False(world.Break(new BlockPos(0, 0, 0)));
    }

    [Fact]
    public void LeViseurTrouveLeBlocEtLaCaseAvant()
    {
        var target = new BlockPos(0, 0, -3);
        var hit = Raycast.Cast(p => p == target ? Block.Pierre : Block.Air,
            new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0, 0, -1), 6);
        Assert.Equal((target, new BlockPos(0, 0, -2)), (hit!.Value.Block, hit.Value.Previous));
    }

    [Fact]
    public void LeJoueurSePoseSurLeSolSansLeTraverser()
    {
        Func<BlockPos, Block?> flat = p => p.Y < 10 ? Block.Pierre : Block.Air;
        var body = new PlayerBody { X = 0.5, Y = 40, Z = 0.5 };
        for (var i = 0; i < 600; i++) body.Step(flat, default, 1.0 / 60);
        Assert.True(body.OnGround);
        Assert.InRange(body.Y, 10, 10.001);
    }

    [Fact]
    public void LeJoueurEstArreteParUnMur()
    {
        Func<BlockPos, Block?> wall = p => p.Y < 10 || p.X >= 3 ? Block.Pierre : Block.Air;
        var body = new PlayerBody { X = 0.5, Y = 10, Z = 0.5 };
        for (var i = 0; i < 300; i++) body.Step(wall, new MoveInput(1, 0, false, true, false), 1.0 / 60);
        Assert.InRange(body.X, 2.69, 2.7);
    }
}

public sealed class SaveTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "lumera-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void SeulsLesChunksModifiesSontEcritsEtRecharges()
    {
        var p = new BlockPos(-20, 300, 33);
        var world = new World(7, WorldStorage.OpenOrCreate(_dir, 7));
        world.GetOrCreate(new ChunkPos(9, 9));
        world.Place(p, Block.Lanterne);
        world.Save();
        Assert.Single(Directory.GetFiles(Path.Combine(_dir, "chunks")));

        var storage = WorldStorage.OpenOrCreate(_dir, 999);
        Assert.Equal(7, storage.Meta.Seed); // la graine d'origine est conservée
        var reloaded = new World(storage.Meta.Seed, storage);
        Assert.Equal(Block.Lanterne, reloaded.GetBlock(p));
        Assert.NotEqual(0, reloaded.GetOrCreate(p.Chunk).ModifiedUtcMs);
    }

    [Fact]
    public void DechargerUnChunkModifieLeSauvegarde()
    {
        var p = new BlockPos(0, 300, 0);
        var world = new World(7, WorldStorage.OpenOrCreate(_dir, 7));
        world.Place(p, Block.Planches);
        world.Unload(p.Chunk);
        Assert.Equal(Block.Planches, world.GetBlock(p));
        // L'écriture se fait en arrière-plan : on l'attend avant d'effacer le dossier d'essai.
        world.Storage!.Flush();
    }

    [Fact]
    public void LaPositionDuJoueurEstGardee()
    {
        var storage = WorldStorage.OpenOrCreate(_dir, 1);
        storage.SavePlayer(new PlayerState(1.5, 200, -3, 0.5f, -0.2f));
        Assert.Equal(new PlayerState(1.5, 200, -3, 0.5f, -0.2f), storage.LoadPlayer());
    }

    [Fact]
    public void DesDonneesAbimeesSontRefusees()
    {
        var good = ChunkCodec.Encode(new TerrainGenerator(1).Generate(new ChunkPos(0, 0)));
        Assert.Throws<InvalidDataException>(() => ChunkCodec.Decode(good[..12]));
        Assert.Throws<InvalidDataException>(() => ChunkCodec.Decode(good[..^20]));
        Assert.Throws<InvalidDataException>(() => ChunkCodec.Decode(new byte[64]));
    }
}

public class MeshTests
{
    [Fact]
    public void UnBlocSeulASixFaces()
    {
        var s = new SectionSnapshot();
        s[8, 8, 8] = Block.Pierre;
        var (solid, liquid) = Mesher.Build(s);
        Assert.Equal(24, solid.Positions.Count);
        Assert.Equal(36, solid.Indices.Count);
        Assert.True(liquid.IsEmpty);
    }

    [Fact]
    public void LaFaceEntreDeuxBlocsNEstPasDessinee()
    {
        var s = new SectionSnapshot();
        s[8, 8, 8] = Block.Pierre;
        s[9, 8, 8] = Block.Pierre;
        Assert.Equal(40, Mesher.Build(s).Solid.Positions.Count);
    }

    [Fact]
    public void UneMarcheDUnPreNeMontrePasDeTerre()
    {
        int DirtSides(int drop)
        {
            var s = new SectionSnapshot();
            s[8, 8, 8] = Block.Herbe;
            s[9, 8 - drop, 8] = Block.Herbe;
            return Mesher.Build(s).Solid.Layers.Count(l => l == (int)Blocks.Get(Block.Herbe).Side);
        }

        // Une marche d'un bloc : le côté tourné vers elle passe à l'herbe (quatre sommets de moins en terre).
        Assert.Equal(DirtSides(2) - 4, DirtSides(1));
    }

    [Fact]
    public void LesTexturesSontCompletes()
    {
        foreach (var tile in Enum.GetValues<Tile>())
        {
            var (color, _) = Textures.Draw(tile);
            Assert.Contains(color.Rgba.Where((_, i) => i % 4 == 3), a => a > 0);
            Assert.Equal((byte)0x89, Png.Encode(color)[0]);
        }
    }
}
