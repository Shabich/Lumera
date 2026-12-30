using System.Diagnostics;
using Lumera.Core;
using Lumera.Core.Net;
using Lumera.Eos;

// Essai réel contre le service d'Epic : connexion, salon, recherche. N'affiche aucune clé ni identifiant.
var root = Directory.GetCurrentDirectory();
using var closing = new Closing();
using var online = EosService.Start("Essai", [Path.Combine(root, "config", "epic.json")],
    [Path.Combine(root, "lib", "eos", "SDK", "Bin")], out var problem);
if (online is null)
{
    Console.WriteLine(problem);
    return 1;
}

bool Until(Func<bool> done, int seconds = 30)
{
    var watch = Stopwatch.StartNew();
    while (!done())
    {
        if (watch.Elapsed > TimeSpan.FromSeconds(seconds)) return false;
        online.Tick();
        Mac.Pump();
    }
    return true;
}

if (!Until(() => online.Ready || !online.Status.EndsWith('…')) || !online.Ready)
{
    Console.WriteLine($"ECHEC connexion : {online.Status}");
    return 1;
}
Console.WriteLine("OK  connexion par Device ID");

// Sur Mac, l'identification est rangée dans le trousseau au nom de ce programme : la laisser ferait demander
// au jeu la permission de la lire. « --oublier » l'efface.
if (args.Contains("--oublier"))
{
    var forget = EosService.ForgetDevice(online);
    var forgotten = Until(() => forget.IsCompleted) && forget.Result;
    Console.WriteLine(forgotten ? "OK  identification de l'appareil effacée" : "ECHEC effacement");
    return forgotten ? 0 : 1;
}

using var identity = Identity.Create();
var friends = new OnlineFriends(online, identity) { MyName = "Essai", Open = true };
var publishing = online.Publish(friends.Card(online.UserId));
var published = Until(() => publishing.IsCompleted) && publishing.Result;
Console.WriteLine(published ? "OK  salon créé, fiche publiée" : $"ECHEC salon : {online.Status}");

var other = OnlineFriends.CodeOf("personne");
foreach (var (what, codes) in new (string, string[])[] { ("un code", [friends.MyCode]), ("plusieurs codes", [other, friends.MyCode]) })
{
    // Le service met quelques secondes à rendre un salon trouvable.
    IReadOnlyList<OnlineLobby>? found = null;
    for (var i = 0; i < 4; i++)
    {
        Until(() => false, 3);
        var search = online.Find(codes);
        if (!Until(() => search.IsCompleted)) break;
        found = search.Result;
        if (found is null or { Count: > 0 }) break;
    }
    Console.WriteLine(found is null ? $"ECHEC recherche ({what}) : {online.Status}"
        : $"OK  recherche ({what}) : {found.Count} salon(s), {found.Count(l => OnlineFriends.Genuine(l, friends.MyCode))} signé(s) correctement");
}

// L'insigne posé par un membre, et relu par le propriétaire du salon (ici la même personne).
var badge = EosService.ShowOwnBadge(online, friends.Badge(online.UserId));
var shown = Until(() => badge.IsCompleted) && badge.Result;
Until(() => false, 2);
var proven = OnlineFriends.ProvenKey(online.MemberBadge(online.UserId), online.UserId) == identity.PublicKey;
Console.WriteLine($"{(shown && proven ? "OK " : "ECHEC")} insigne de membre : posé {(shown ? "oui" : "non")}, relu et vérifié {(proven ? "oui" : "non")}");

// Les paquets : envoyés à soi-même, faute d'un deuxième joueur sur ce Mac.
var sent = online.Send(online.UserId, [1, 2, 3]);
var back = Until(() => online.TryReceive(out _, out _), 8);
Console.WriteLine($"--  paquet à soi-même : envoi {(sent ? "accepté" : "refusé")}, {(back ? "reçu" : "rien reçu")}");
// Toute une partie (hôte et invité) par les vrais paquets d'Epic, en boucle sur soi-même.
var loop = new Loop(online);
var world = new World(5);
using (var host = new HostSession(world, "Hôte", "ABCD2345", System.Net.IPAddress.Loopback, 0))
{
    host.Listen(new PeerHub(loop.Host, _ => true, Protocol.MaxFromGuest));
    // Par Internet le code ne suffit pas : l'hôte doit connaître l'identité de l'invité.
    using var visitor = Identity.Create();
    host.Trusted = key => key == visitor.PublicKey;
    using var guest = ClientSession.Over(PeerHub.Connect(loop.Guest, online.UserId, Protocol.MaxMessage), "", "Invité", visitor);
    var copy = new World(5);
    bool Play(Func<bool> done) => Until(() => { host.Poll(0.3); guest.Poll(0.3); return done(); }, 20);
    var welcomed = Play(() => guest.Welcome is not null || guest.Ended is not null) && guest.Ended is null;
    if (welcomed) guest.Attach(copy);
    var block = new BlockPos(2, 300, 2);
    world.SetBlock(block, Block.Pierre);
    host.LocalEdit(block, Block.Pierre);
    var seen = welcomed && Play(() => copy.Peek(block) == Block.Pierre);
    Console.WriteLine($"{(seen ? "OK " : "ECHEC")} partie par les paquets Epic (boucle locale) : entrée {(welcomed ? "oui" : "non")}, bloc reçu {(seen ? "oui" : "non")} {guest.Ended}");
}

var join = online.Join(new OnlineLobby("0123456789abcdef0123456789abcdef", online.UserId, new Dictionary<string, string>()), friends.Badge(online.UserId));
Until(() => join.IsCompleted);
Console.WriteLine($"--  rejoindre un salon qui n'existe pas : {(join.IsCompleted ? join.Result : "pas de réponse")}");
return published ? 0 : 1;

/// <summary>Sur Mac, le SDK a besoin que la boucle d'événements du fil principal tourne (le jeu le fait déjà).</summary>
static class Mac
{
    private const string Foundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    [System.Runtime.InteropServices.DllImport(Foundation)]
    private static extern int CFRunLoopRunInMode(IntPtr mode, double seconds, bool returnAfterSource);

    public static void Pump()
    {
        if (!OperatingSystem.IsMacOS()) { Thread.Sleep(20); return; }
        var mode = System.Runtime.InteropServices.Marshal.ReadIntPtr(System.Runtime.InteropServices.NativeLibrary.GetExport(
            System.Runtime.InteropServices.NativeLibrary.Load(Foundation), "kCFRunLoopDefaultMode"));
        CFRunLoopRunInMode(mode, 0.02, false);
    }
}

/// <summary>Fermé en dernier : arrête le SDK une fois la connexion rendue.</summary>
sealed class Closing : IDisposable
{
    public void Dispose() => EosService.Shutdown();
}

/// <summary>Fait croire à deux joueurs : un octet en tête de paquet dit à qui il est destiné.</summary>
sealed class Loop
{
    private readonly IOnline _online;
    private readonly Queue<(string, byte[])>[] _queues = [new(), new()];
    public readonly IPeerNet Host, Guest;

    public Loop(IOnline online)
    {
        _online = online;
        Host = new End(this, 0);
        Guest = new End(this, 1);
    }

    private sealed class End(Loop loop, byte side) : IPeerNet
    {
        public int MaxPacket => loop._online.MaxPacket - 1;
        public event Action<string>? PeerLost { add { } remove { } }
        public bool Send(string peer, byte[] packet) => loop._online.Send(peer, [(byte)(1 - side), .. packet]);

        public bool TryReceive(out string peer, out byte[] packet)
        {
            while (loop._online.TryReceive(out var from, out var data))
                loop._queues[data[0]].Enqueue((from, data[1..]));
            var found = loop._queues[side].TryDequeue(out var next);
            (peer, packet) = found ? next : ("", []);
            return found;
        }
    }
}
