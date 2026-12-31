using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>
/// Chronomètre ce que le jeu à plusieurs coûte au fil principal (les temps s'affichent, sans seuil).
/// Long, donc seulement à la demande : LUMERA_PERF=1 dotnet test --filter NetPerfTests --logger "console;verbosity=detailed"
/// </summary>
[Collection("chronometre")]
public sealed class NetPerfTests(ITestOutputHelper output)
{
    private void Say(string label, double ms) => output.WriteLine($"{label}: {ms:F3} ms");

    private static double Time(Action action)
    {
        var watch = Stopwatch.StartNew();
        action();
        return watch.Elapsed.TotalMilliseconds;
    }

    [Fact]
    public async Task CoutSurLeFilPrincipal()
    {
        if (Environment.GetEnvironmentVariable("LUMERA_PERF") != "1") return;
        var folder = Directory.CreateTempSubdirectory("lumera-perf").FullName;
        try
        {
            var world = new World(5, WorldStorage.OpenOrCreate(Path.Combine(folder, "w", "a"), 5));
            var chunks = new List<Chunk>();
            for (var z = 0; z < 8; z++)
            for (var x = 0; x < 16; x++)
            {
                var c = world.GetOrCreate(new ChunkPos(x, z));
                world.SetBlock(new BlockPos(x * 16 + 1, 250, z * 16 + 1), Block.Lanterne);
                chunks.Add(c);
            }

            var data = new List<byte[]>();
            Say("Compresser un chunk (moyenne)", Time(() => { foreach (var c in chunks) data.Add(ChunkCodec.Encode(c)); }) / chunks.Count);
            Say("Décompresser un chunk (moyenne)", Time(() => { foreach (var d in data) ChunkCodec.Decode(d); }) / data.Count);
            output.WriteLine($"Taille moyenne : {data.Average(d => d.Length):F0} octets");
            Say("Sauvegarde automatique de 128 chunks (ce que le jeu attend)", Time(world.SaveLater));
            Say("Fin de l'écriture (en arrière-plan ou en quittant)", Time(world.Save));
            Say("Index des chunks modifiés", Time(() => { for (var i = 0; i < 20; i++) world.ModifiedIndex(); }) / 20);

            // 4000 chunks modifiés connus : ce que l'hôte doit parcourir pour chaque ami.
            var source = Path.Combine(folder, "w", "a", "chunks");
            for (var i = 0; i < 4000; i++)
            {
                var far = new Chunk(new ChunkPos(1000 + i % 100, 1000 + i / 100)) { ModifiedUtcMs = 1000 };
                File.WriteAllBytes(Path.Combine(source, $"c.{far.Pos.X}.{far.Pos.Z}.lmc"), ChunkCodec.Encode(far));
            }

            using var host = new HostSession(world, "Hôte", "ABCD2345", IPAddress.Loopback, 0);
            host.LocalMove(0, 300, 0, 0);
            var clients = new List<ClientSession>();
            for (var i = 0; i < 7; i++)
                clients.Add(await ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", $"Ami{i}"));
            var wait = Stopwatch.StartNew();
            while (clients.Any(c => c.Welcome is null) && wait.Elapsed < TimeSpan.FromSeconds(20))
            {
                host.Poll(0.3);
                foreach (var c in clients) c.Poll(0.3);
                Thread.Sleep(2);
            }
            var worlds = clients.Select((_, i) => new World(5, WorldStorage.OpenOrCreate(Path.Combine(folder, "g", $"{i}"), 5))).ToList();
            for (var i = 0; i < 7; i++) clients[i].Attach(worlds[i]);

            var hostTimes = new List<double>();
            var guestTimes = new List<double>();
            var received = 0;
            foreach (var c in clients) c.ChunkReplaced += _ => received++;
            var run = Stopwatch.StartNew();
            while (run.Elapsed < TimeSpan.FromSeconds(8))
            {
                hostTimes.Add(Time(() => host.Poll(0.3)));
                guestTimes.Add(Time(() => clients[0].Poll(0.3)));
                foreach (var c in clients.Skip(1)) c.Poll(0.3);
                Thread.Sleep(8);
            }
            Report("Image de l'hôte (7 amis qui rattrapent)", hostTimes);
            Report("Image d'un invité", guestTimes);
            output.WriteLine($"Chunks reçus en {run.Elapsed.TotalSeconds:F0} s : {received}");

            var creatures = Enumerable.Range(0, 600).Select(i => new Creature
            {
                Id = i, Species = i % 50 == 0 ? Species.Baleine : Species.CerfLanterne, X = i % 60 - 30, Y = 300, Z = i / 20 - 15,
            }).ToList();
            var before = GC.GetAllocatedBytesForCurrentThread();
            Say("Partage de 600 créatures à 7 amis", Time(() => { for (var i = 0; i < 100; i++) host.ShareCreatures(creatures); }) / 100);
            output.WriteLine($"Mémoire par partage : {(GC.GetAllocatedBytesForCurrentThread() - before) / 100 / 1024} Ko");

            var farm = new Livestock(Path.Combine(folder, "animals.json"));
            var animals = Enumerable.Range(0, 48)
                .Select(i => new FarmAnimal($"a{i}", Species.Pelotin, i, 100, 0, 0, 0, 0, 0, 10)).ToList();
            Say("Fusion d'un élevage de 48 animaux", Time(() => farm.Merge(animals)));
            foreach (var c in clients) c.Dispose();
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    private void Report(string label, List<double> times)
    {
        times.Sort();
        output.WriteLine($"{label}: moyenne {times.Average():F3} ms, 99 % {times[times.Count * 99 / 100]:F3} ms, pire {times[^1]:F3} ms");
    }
}
