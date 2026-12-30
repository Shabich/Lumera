using System.Net.Sockets;

namespace Lumera.Core.Net;

/// <summary>Par où la relève passe : le réseau local, et Internet s'il est là.</summary>
public sealed record NetPaths(System.Net.IPAddress Listen, int Port)
{
    /// <summary>Le service en ligne, s'il est lancé (il peut arriver en cours de partie).</summary>
    public IOnline? Online { get; set; }
    public Func<IReadOnlyDictionary<string, string>>? Badge { get; set; }
    /// <summary>Le temps laissé à chaque successeur pour ouvrir avant de passer au suivant.</summary>
    public TimeSpan Turn { get; init; } = TimeSpan.FromSeconds(10);
    /// <summary>La même chose par Internet : chercher et rejoindre un salon prend plus de temps.</summary>
    public TimeSpan OnlineTurn { get; init; } = TimeSpan.FromSeconds(25);
    /// <summary>Entre deux recherches d'une partie rivale.</summary>
    public TimeSpan Watch { get; init; } = TimeSpan.FromSeconds(5);
    /// <summary>La même chose par Internet (le service limite les recherches).</summary>
    public TimeSpan OnlineWatch { get; init; } = TimeSpan.FromSeconds(30);
    /// <summary>Quand l'hôte juge sa liaison mauvaise et passe la main.</summary>
    public LinkRules Link { get; init; } = new();
}

/// <summary>Ouvre une liaison vers quelqu'un, par Internet : salon du joueur, puis liaison directe.</summary>
internal static class OnlinePath
{
    public static async Task<OnlineLobby?> Lobby(IOnline online, Peer peer)
    {
        var code = OnlineFriends.CodeOf(peer.Key);
        var found = await online.Find([code]);
        return found?.Where(l => OnlineFriends.Genuine(l, code))
            .FirstOrDefault(l => l.Card.GetValueOrDefault("OPEN") == "1");
    }
}

/// <summary>
/// L'hôte est parti. Chacun suit la même liste : à son tour, le joueur suivant ouvre sa copie ; les autres
/// essaient de le joindre. Si l'hôte n'a pas dit au revoir, on tente d'abord de le retrouver.
/// </summary>
public sealed class Takeover : IDisposable
{
    private sealed class Attempt
    {
        public Task<ClientSession?>? Connecting;
        public ClientSession? Client;
        public DateTime Started, Retry;
        /// <summary>L'essai en cours passe par Internet ; sinon, le prochain essaiera peut-être par là.</summary>
        public bool Online, TryOnline;
    }

    private readonly Succession _plan;
    private readonly Identity _identity;
    private readonly string _name;
    private readonly int _look;
    private readonly NetPaths _net;
    private readonly Func<HostSession?> _open;
    private readonly List<Peer> _peers;
    private readonly Dictionary<Peer, Attempt> _attempts = [];
    private readonly DateTime _start = DateTime.UtcNow;
    private readonly TimeSpan _turn;
    private int _me;

    /// <summary>Nous avons retrouvé la partie (liaison prête, monde pas encore attaché).</summary>
    public ClientSession? Joined { get; private set; }
    /// <summary>C'est nous qui avons pris la suite.</summary>
    public HostSession? Hosting { get; private set; }
    public bool Failed { get; private set; }
    /// <summary>L'hôte avait dit au revoir.</summary>
    public bool Clean { get; }
    public bool Done => Joined is not null || Hosting is not null || Failed;

    public Takeover(Succession plan, Identity identity, string name, int look, bool clean, NetPaths net,
        Func<HostSession?> open, Func<string, bool>? member = null)
    {
        (_plan, _identity, _name, _look, _net, _open, Clean) = (plan, identity, name, look, net, open, clean);
        // Seuls les membres du monde comptent, et un hôte qui a dit au revoir ne revient pas tout de suite.
        _peers = (clean ? plan.Next : plan.Everyone).Where(p => member?.Invoke(p.Key) != false).ToList();
        _me = _peers.FindIndex(p => p.Key == identity.PublicKey);
        _turn = net.Online is not null && plan.Everyone.Any(p => p.OnlineId.Length > 0) ? net.OnlineTurn : net.Turn;
    }

    public void Update()
    {
        if (Done) return;
        var turn = (int)((DateTime.UtcNow - _start) / _turn);
        if (_me >= 0 && turn >= _me && !Attempting())
        {
            Clear();
            Hosting = _open();
            if (Hosting is not null) return;
            // Impossible d'ouvrir (port pris, par exemple) : on laisse la place au suivant.
            _me = -1;
        }
        if (turn >= _peers.Count + 2)
        {
            Clear();
            Failed = true;
            return;
        }
        var online = _attempts.Values.Any(a => a.Online && (a.Connecting is not null || a.Client is not null));
        // Tous ceux dont le tour est venu : un successeur en retard reste joignable.
        for (var i = 0; i < _peers.Count && i <= turn; i++)
        {
            var peer = _peers[i];
            if (peer.Key == _identity.PublicKey) continue;
            if (!_attempts.TryGetValue(peer, out var attempt)) _attempts[peer] = attempt = new Attempt();
            Step(peer, attempt, ref online);
            if (Joined is not null) return;
        }
    }

    /// <summary>Quelqu'un a répondu et va nous accueillir : on ne s'ouvre pas sous son nez.</summary>
    private bool Attempting() => _attempts.Values.Any(a => a.Client is { Ended: null, Answered: true });

    private void Step(Peer peer, Attempt attempt, ref bool onlineBusy)
    {
        var now = DateTime.UtcNow;
        if (attempt.Client is { } client)
        {
            client.Poll(0);
            if (client.Welcome is { } welcome && welcome.WorldId == _plan.WorldId)
            {
                Joined = client;
                attempt.Client = null;
                Clear();
            }
            else if (client.Ended is not null || client.Welcome is not null || now - attempt.Started > _turn)
                Forget(attempt, now);
            return;
        }
        if (attempt.Connecting is { } task)
        {
            if (!task.IsCompleted) return;
            attempt.Connecting = null;
            // Par Internet on insiste moins vite (le service limite les recherches), mais plusieurs fois par tour.
            attempt.Retry = now + (attempt.Online ? TimeSpan.FromSeconds(Math.Min(3, _turn.TotalSeconds / 6)) : TimeSpan.FromMilliseconds(250));
            if (task.IsCompletedSuccessfully && task.Result is { } made)
            {
                made.Expected = peer.Key;
                (attempt.Client, attempt.Started) = (made, now);
            }
            else _ = task.Exception;
            return;
        }
        if (now < attempt.Retry) return;
        // Un seul essai par Internet à la fois : les liaisons se partageraient les mêmes paquets.
        var possible = _net.Online is { Ready: true } && peer.OnlineId.Length > 0;
        if (possible && (peer.Address.Length == 0 || attempt.TryOnline))
        {
            if (onlineBusy) return;
            onlineBusy = true;
            (attempt.Online, attempt.TryOnline) = (true, false);
            attempt.Connecting = OverInternet(_net.Online!, peer);
        }
        else if (peer.Address.Length > 0)
        {
            (attempt.Online, attempt.TryOnline) = (false, true);
            attempt.Connecting = OverNetwork(peer);
        }
    }

    private async Task<ClientSession?> OverNetwork(Peer peer) =>
        await ClientSession.ConnectAsync(peer.Address, peer.Port, "", _name, _identity, _look).ConfigureAwait(false);

    private async Task<ClientSession?> OverInternet(IOnline online, Peer peer)
    {
        // Pas de ConfigureAwait : le service en ligne s'utilise depuis le fil du jeu.
        if (await OnlinePath.Lobby(online, peer) is not { } lobby) return null;
        if (await online.Join(lobby, _net.Badge?.Invoke() ?? new Dictionary<string, string>()) is not null) return null;
        return ClientSession.Over(PeerHub.Connect(online, lobby.Owner, Protocol.MaxMessage, online.Leave), "", _name, _identity, _look);
    }

    private static void Forget(Attempt attempt, DateTime now)
    {
        attempt.Client?.Dispose();
        attempt.Client = null;
        attempt.Retry = now + TimeSpan.FromMilliseconds(250);
    }

    private void Clear()
    {
        foreach (var attempt in _attempts.Values)
        {
            attempt.Client?.Dispose();
            // Une liaison qui aboutit trop tard est refermée.
            attempt.Connecting?.ContinueWith(t =>
            {
                if (t.IsCompletedSuccessfully) t.Result?.Dispose();
                else _ = t.Exception;
            }, TaskContinuationOptions.ExecuteSynchronously);
        }
        _attempts.Clear();
    }

    public void Dispose()
    {
        Clear();
        Joined?.Dispose();
        Hosting?.Dispose();
    }
}

/// <summary>
/// Cherche une autre partie ouverte du même monde (l'ancien hôte revenu, ou un successeur ouvert à côté).
/// Elle ne fait que regarder : personne ne se présente tant qu'on n'a pas décidé de la rejoindre.
/// </summary>
public sealed class RivalWatch(NetPaths net)
{
    private Task<(Peer Peer, Claim Claim)?>? _looking;
    private DateTime _next, _nextOnline;
    private int _turn;
    /// <summary>Le premier battement vu dans le salon de chacun.</summary>
    private readonly Dictionary<string, string> _beats = [];

    /// <summary>La partie de ce monde qui l'emporte sur la nôtre, ou null pour l'instant.</summary>
    public Peer? Update(IReadOnlyList<Peer> targets, Claim mine)
    {
        if (_looking is { IsCompleted: true } done)
        {
            _looking = null;
            if (done.IsCompletedSuccessfully && done.Result is { } found && targets.Contains(found.Peer) &&
                found.Claim.World == mine.World && found.Claim.Beats(mine))
                return found.Peer;
            if (done.IsFaulted) _ = done.Exception;
        }
        var now = DateTime.UtcNow;
        if (_looking is not null || targets.Count == 0 || now < _next) return null;
        var peer = targets[_turn++ % targets.Count];
        // Toute la liste est parcourue en une période.
        _next = now + net.Watch / targets.Count;
        if (net.Online is { Ready: true } online && peer.OnlineId.Length > 0 && now >= _nextOnline)
        {
            _nextOnline = now + net.OnlineWatch / targets.Count;
            _looking = Online(online, peer);
        }
        else if (peer.Address.Length > 0) _looking = Network(peer);
        return null;
    }

    private static async Task<(Peer, Claim)?> Network(Peer peer)
    {
        using var client = new TcpClient();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            await client.ConnectAsync(peer.Address, peer.Port, limit.Token).ConfigureAwait(false);
            var stream = client.GetStream();
            var header = new byte[4];
            await stream.ReadExactlyAsync(header, limit.Token).ConfigureAwait(false);
            var length = BitConverter.ToInt32(header);
            if (length is < 1 or > 256) return null;
            var body = new byte[length];
            await stream.ReadExactlyAsync(body, limit.Token).ConfigureAwait(false);
            using var r = new BinaryReader(new MemoryStream(body));
            if ((Msg)r.ReadByte() != Msg.Challenge) return null;
            r.ReadExact(64);
            int epoch = r.ReadInt32(), players = r.ReadByte();
            var world = r.ReadInt64();
            // Une autre partie (parfois la nôtre) peut répondre à une ancienne adresse : ce n'est pas lui.
            return r.ReadInt64() == Claim.Tag(peer.Key) ? (peer, new Claim(players, epoch, peer.Key, world)) : null;
        }
        catch (Exception e) when (e is SocketException or IOException or OperationCanceledException or InvalidDataException
                                      or ArgumentException) { return null; }
    }

    private async Task<(Peer, Claim)?> Online(IOnline online, Peer peer)
    {
        if (await OnlinePath.Lobby(online, peer) is not { } lobby) return null;
        var card = lobby.Card;
        // Un salon peut traîner après un départ : on attend de le voir vivre.
        var beat = card.GetValueOrDefault("T") ?? "";
        if (!_beats.TryGetValue(peer.Key, out var first))
        {
            _beats[peer.Key] = beat;
            return null;
        }
        if (first == beat) return null;
        return int.TryParse(card.GetValueOrDefault("EP"), out var epoch) &&
            int.TryParse(card.GetValueOrDefault("N"), out var players) &&
            long.TryParse(card.GetValueOrDefault("W"), out var world)
            ? (peer, new Claim(players, epoch, peer.Key, world)) : null;
    }
}
