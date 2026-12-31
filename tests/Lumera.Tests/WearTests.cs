using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

/// <summary>L'usure des armes et des outils : elle avance, elle casse, et elle suit l'objet partout.</summary>
[Collection("chronometre")]
public sealed class WearTests
{
    private static readonly BlockPos Chest = new(1, 300, 1);

    [Fact]
    public void SeulsDesObjetsNonEmpilablesSUsentEtLesMeilleursDurentPlus()
    {
        Assert.All(Items.List.Where(i => Durability.MaxUses(i.Id) > 0), i => Assert.Equal(1, i.MaxStack));
        Assert.All(Items.List.Where(i => i.Tool != ToolKind.None), i => Assert.True(Durability.MaxUses(i.Id) > 0, i.Name));
        foreach (var id in new[] { Items.Cape, Items.Bottes, Items.Talisman, (int)Block.Pierre })
            Assert.Equal(0, Durability.MaxUses(id));
        Assert.True(Durability.MaxUses(Items.PiocheBois) < Durability.MaxUses(Items.PiochePierre));
        Assert.True(Durability.MaxUses(Items.PiochePierre) < Durability.MaxUses(Items.PiocheLunargent));
    }

    [Fact]
    public void UnOutilSUsePuisSeBrise()
    {
        var bag = new Bag();
        bag.Add(Items.PiocheBois, 1);
        var max = Durability.MaxUses(Items.PiocheBois);
        for (var i = 1; i < max; i++) Assert.False(bag.Wear(0));
        Assert.Equal(max - 1, bag.Slots[0]!.Wear);
        Assert.True(bag.Wear(0));
        Assert.Null(bag.Slots[0]);
        Assert.False(bag.Wear(0));
    }

    [Fact]
    public void CeQuiNeSUsePasResteIntact()
    {
        var bag = new Bag();
        bag.Add((int)Block.Pierre, 3);
        Assert.False(bag.Wear(0));
        Assert.Equal(new Stack((int)Block.Pierre, 3), bag.Slots[0]);
    }

    [Fact]
    public void DeplacerGardeLUsureEtEchangeDeuxOutilsPareils()
    {
        var bag = new Bag();
        bag.Slots[0] = new Stack(Items.HacheBois, 1, 12);
        bag.Move(0, 5);
        Assert.Equal(12, bag.Slots[5]!.Wear);
        bag.Slots[6] = new Stack(Items.HacheBois, 1);
        bag.Move(5, 6);
        Assert.Equal((0, 12), (bag.Slots[5]!.Wear, bag.Slots[6]!.Wear));
        bag.Swap(5, 6);
        Assert.Equal(12, bag.Slots[5]!.Wear);
    }

    [Fact]
    public void LaSauvegardeGardeLUsureMemeSacPlein()
    {
        var bag = new Bag();
        bag.Slots[0] = new Stack(Items.EpeePierre, 1, 40);
        for (var i = 1; i < Bag.Size; i++) bag.Slots[i] = new Stack((int)Block.Terre, 64);
        bag.Keep(Items.Houe, 1, 7);
        var copy = new Bag();
        copy.Load(JsonSerializer.Deserialize<BagState>(JsonSerializer.Serialize(bag.Save())));
        Assert.Equal(40, copy.Slots[0]!.Wear);
        Assert.Equal(new Stack(Items.Houe, 1, 7), Assert.Single(copy.Waiting));
        copy.Slots[3] = null;
        Assert.True(copy.Reclaim());
        Assert.Equal(new Stack(Items.Houe, 1, 7), copy.Slots[3]);
        Assert.Empty(copy.Waiting);
    }

    [Fact]
    public void UneVieilleSauvegardeDonneDesObjetsNeufs()
    {
        var old = """
            {"Slots":[{"Index":2,"Item":1001,"Count":1}],"Debt":{},"Overflow":{},
             "Ledger":[{"X":0,"Z":0,"Items":{"2":3}}],"Discovered":[1001]}
            """;
        var bag = new Bag();
        bag.Load(JsonSerializer.Deserialize<BagState>(old));
        Assert.Equal(new Stack(Items.PiocheBois, 1), bag.Slots[2]);
        Assert.Equal(new Stack(1001, 1), JsonSerializer.Deserialize<Stack>("""{"Item":1001,"Count":1}"""));
    }

    [Fact]
    public void LeCoffreGardeLUsureSurLeDisque()
    {
        var world = new World(1);
        world.Place(Chest, Block.Coffre);
        world.Deposit(Chest, (int)Block.Pierre, 2);
        var plain = ChunkCodec.Encode(world.GetOrCreate(Chest.Chunk));
        // Sans outil usé, le format ne change pas.
        Assert.Equal(2, plain[4]);
        world.Deposit(Chest, Items.PiochePierre, 1, 99);
        var data = ChunkCodec.Encode(world.GetOrCreate(Chest.Chunk));
        Assert.Equal(3, data[4]);
        var slots = ChunkCodec.Decode(data).Chests[(1, 300, 1)];
        Assert.Equal(new Stack((int)Block.Pierre, 2), slots[0]);
        Assert.Equal(new Stack(Items.PiochePierre, 1, 99), slots[1]);
    }

    [Fact]
    public void AnnulerUnCoffreRendLOutilAussiUseQuAvant()
    {
        var bag = new Bag();
        var chunk = new ChunkPos(0, 0);
        bag.Note(chunk, Items.EpeeBois, -1, 30); // rangée dans un coffre hors connexion
        var copy = new Bag();
        copy.Load(JsonSerializer.Deserialize<BagState>(JsonSerializer.Serialize(bag.Save())));
        copy.Revert(chunk);
        Assert.Equal(new Stack(Items.EpeeBois, 1, 30), copy.Slots[0]);
    }

    [Fact]
    public async Task LeCoffreDUnAmiNeReparePas()
    {
        var host = new World(3);
        host.Place(Chest, Block.Coffre);
        host.Deposit(Chest, Items.HachePierre, 1, 21);
        using var server = new HostSession(host, "Aube", "ABCD2345", IPAddress.Loopback, 0);
        server.LocalMove(0.5, 300, 0.5, 0);
        using var client = await ClientSession.ConnectAsync("127.0.0.1", server.Port, "ABCD2345", "Brume");
        var guest = new World(3);
        var bag = new Bag();
        client.Received += (item, n, wear, enchant) => bag.Add(item, n, wear, enchant);
        void Until(Func<bool> done)
        {
            var watch = Stopwatch.StartNew();
            while (!done())
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé " + client.Ended);
                server.Poll(0.3);
                client.Poll(0.3);
                Thread.Sleep(2);
            }
        }
        Until(() => client.Welcome is not null);
        client.Attach(guest);
        client.LocalMove(0.5, 300, 0.5, 0);
        Until(() => guest.GetBlock(Chest) == Block.Coffre);

        client.OpenChest(Chest);
        Until(() => guest.ChestAt(Chest)![0]?.Wear == 21);
        client.Take(Chest, 0);
        Until(() => bag.Slots[0] is not null);
        Assert.Equal(21, bag.Slots[0]!.Wear);
        client.Deposit(Chest, Items.HachePierre, 1, 22);
        Until(() => host.ChestAt(Chest)![0]?.Wear == 22 && guest.ChestAt(Chest)![0]?.Wear == 22);
    }
}
