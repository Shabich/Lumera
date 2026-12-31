using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public class EnchantTests
{
    private static readonly BlockPos Chest = new(1, 300, 1);
    private static int Carved => (int)Kit.Find(3, "Pierre ciselée").First;
    private static int Packed(int endurance, int creuse) =>
        Enchants.With(Enchants.With(0, Enchantment.Endurance, endurance), Enchantment.CreuseMontagne, creuse);

    private static Bag Rich(int item, int wear = 0)
    {
        var bag = new Bag();
        bag.Slots[0] = new Stack(item, 1, wear);
        bag.Add(Carved, 16);
        bag.Add((int)Block.Lunargent, 4);
        bag.Add((int)Block.Cristal, 8);
        bag.Add(Items.Croc, 6);
        return bag;
    }

    [Fact]
    public void LesNiveauxSeRangentDansUnSeulNombre()
    {
        var both = Packed(3, 2);
        Assert.Equal(3, Enchants.Level(both, Enchantment.Endurance));
        Assert.Equal(2, Enchants.Level(both, Enchantment.CreuseMontagne));
        Assert.True(Enchants.IsValid(Items.PiocheBois, both));
        // Creuse-montagne ne va que sur les pioches ; rien ne va sur la pierre.
        Assert.False(Enchants.IsValid(Items.EpeeBois, both));
        Assert.Equal(Packed(3, 0), Enchants.Clamp(Items.EpeeBois, both));
        Assert.Equal(0, Enchants.Clamp((int)Block.Pierre, both));
        Assert.Equal(0, Enchants.Clamp(Items.PiocheBois, 1 << 20));
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(3, 4)]
    public void EnduranceFaitDurerPlusLongtemps(int level, int times)
    {
        var bag = new Bag();
        bag.Slots[0] = new Stack(Items.PiocheBois, 1, 0, Packed(level, 0));
        var uses = 1;
        while (!bag.Wear(0)) uses++;
        Assert.Equal(Durability.MaxUses(Items.PiocheBois) * times, uses);
        Assert.Null(bag.Slots[0]); // cassé : l'enchantement est perdu avec l'objet
    }

    [Fact]
    public void CreuseMontagneAccelereLaPierreSeulement()
    {
        var plain = Items.BreakSeconds(Block.Pierre, Items.PiochePierre);
        Assert.Equal(plain / 1.5, Items.BreakSeconds(Block.Pierre, Items.PiochePierre, Packed(0, 1)), 6);
        Assert.Equal(plain / 2.5, Items.BreakSeconds(Block.Pierre, Items.PiochePierre, Packed(0, 3)), 6);
        Assert.Equal(Items.BreakSeconds(Block.Terre, Items.PiochePierre), Items.BreakSeconds(Block.Terre, Items.PiochePierre, Packed(0, 3)));
    }

    [Fact]
    public void LOffrandeEstConsommeeEtLaBarreNeBougePas()
    {
        var bag = Rich(Items.PiocheBois, 75);
        Assert.True(Enchants.Offer(bag, 0, Enchantment.Endurance));
        Assert.Equal(new Stack(Items.PiocheBois, 1, 150, Packed(1, 0)), bag.Slots[0]);
        Assert.Equal((0, 0, 8, 6), (bag.Count(Carved), bag.Count((int)Block.Lunargent), bag.Count((int)Block.Cristal), bag.Count(Items.Croc)));
    }

    [Fact]
    public void LeNiveau2DemandeDAvoirAideLesOrunes()
    {
        var bag = Rich(Items.PiocheBois);
        Assert.True(Enchants.Offer(bag, 0, Enchantment.Endurance));
        Assert.False(Enchants.Offer(bag, 0, Enchantment.Endurance));
        Assert.Equal(8, bag.Count((int)Block.Cristal));
        bag.Helped.Add(People.Orune);
        Assert.True(Enchants.Offer(bag, 0, Enchantment.Endurance));
        // Niveau 3 : il faut une relique.
        Assert.NotNull(Enchants.Refusal(bag, 0, Enchantment.Endurance));
        bag.Add(Items.ReliqueDorrun, 1);
        Assert.True(Enchants.Offer(bag, 0, Enchantment.Endurance));
        Assert.NotNull(Enchants.Refusal(bag, 0, Enchantment.Endurance));
        Assert.Equal(3, Enchants.Level(bag.Slots[0]!.Enchant, Enchantment.Endurance));
    }

    [Fact]
    public void RienNestPrisQuandDorrunRefuse()
    {
        var bag = Rich(Items.EpeeBois);
        Assert.False(Enchants.Offer(bag, 0, Enchantment.CreuseMontagne));
        bag.Remove((int)Block.Lunargent, 1);
        Assert.False(Enchants.Offer(bag, 0, Enchantment.Endurance));
        Assert.Equal((16, 3), (bag.Count(Carved), bag.Count((int)Block.Lunargent)));
        Assert.Equal(new Stack(Items.EpeeBois, 1), bag.Slots[0]);
    }

    [Fact]
    public void LeSacGardeLesEnchantementsEtLAide()
    {
        var bag = new Bag();
        bag.Slots[0] = new Stack(Items.EpeePierre, 1, 500, Packed(1, 0));
        for (var i = 1; i < Bag.Size; i++) bag.Slots[i] = new Stack((int)Block.Terre, 64);
        bag.Keep(Items.PiocheBois, 1, 0, Packed(0, 2));
        bag.Helped.Add(People.Orune);
        var copy = new Bag();
        copy.Load(JsonSerializer.Deserialize<BagState>(JsonSerializer.Serialize(bag.Save())));
        Assert.Equal(new Stack(Items.EpeePierre, 1, 500, Packed(1, 0)), copy.Slots[0]);
        Assert.Equal(new Stack(Items.PiocheBois, 1, 0, Packed(0, 2)), Assert.Single(copy.Waiting));
        Assert.Contains(People.Orune, copy.Helped);
    }

    [Fact]
    public void AnnulerUnCoffreRendLOutilEnchante()
    {
        var bag = new Bag();
        var chunk = new ChunkPos(0, 0);
        bag.Note(chunk, Items.PiocheBois, -1, 0, Packed(0, 1)); // rangée dans un coffre hors connexion
        bag.Revert(chunk);
        Assert.Equal(new Stack(Items.PiocheBois, 1, 0, Packed(0, 1)), bag.Slots[0]);
    }

    [Fact]
    public void LeCoffreLesGardeSurLeDisque()
    {
        var world = new World(1);
        world.Place(Chest, Block.Coffre);
        world.Deposit(Chest, Items.PiochePierre, 1, 900, Packed(2, 3));
        var data = ChunkCodec.Encode(world.GetOrCreate(Chest.Chunk));
        Assert.Equal(4, data[4]);
        Assert.Equal(new Stack(Items.PiochePierre, 1, 900, Packed(2, 3)), ChunkCodec.Decode(data).Chests[(1, 300, 1)][0]);
    }

    [Fact]
    public async Task LeCoffreDUnAmiLesGarde()
    {
        var host = new World(3);
        host.Place(Chest, Block.Coffre);
        host.Deposit(Chest, Items.PiochePierre, 1, 900, Packed(2, 1));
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
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30), "délai dépassé " + client.Ended);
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
        Until(() => guest.ChestAt(Chest)![0]?.Enchant == Packed(2, 1));
        client.Take(Chest, 0);
        Until(() => bag.Slots[0] is not null);
        Assert.Equal(new Stack(Items.PiochePierre, 1, 900, Packed(2, 1)), bag.Slots[0]);
        client.Deposit(Chest, Items.PiochePierre, 1, 901, Packed(2, 1));
        Until(() => host.ChestAt(Chest)![0]?.Wear == 901);
        Assert.Equal(Packed(2, 1), host.ChestAt(Chest)![0]!.Enchant);
    }
}
