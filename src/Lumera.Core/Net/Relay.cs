namespace Lumera.Core.Net;

/// <summary>
/// Veille sur la partie d'un joueur et change de session quand il le faut : relève de l'hôte parti,
/// retour chez une partie qui l'emporte sur la nôtre. Le jeu l'appelle à chaque image, depuis son fil principal.
/// </summary>
public sealed class Relay : IDisposable
{
    private readonly World _world;
    private readonly Identity _identity;
    private readonly string _name;
    private readonly int _look;
    private readonly Members _members;
    private readonly NetPaths _net;
    /// <summary>Où l'on garde la liste de relève de ce monde (null : en mémoire seulement).</summary>
    private readonly string? _path;
    private readonly RivalWatch _watch;
    private Takeover? _takeover;
    private Succession? _plan;
    /// <summary>Depuis quand nos parties se sont peut-être séparées (dates des chunks), ou null.</summary>
    private long? _splitSince;
    private bool _disposed, _doubt;
    private string _announced = "";
    /// <summary>Nous avons fermé notre partie pour en rejoindre une autre : sa relève, si cela échoue.</summary>
    private int? _gaveWay;
    /// <summary>Tous ceux qu'on a vus dans une liste de relève : là qu'on cherche une partie rivale.</summary>
    private readonly Dictionary<string, Peer> _known = [];
    private Succession? _seen;
    /// <summary>Jusqu'à quand, en jouant seul, on cherche la partie qui a pris la suite.</summary>
    private readonly DateTime _visitUntil;

    public Session? Session { get; private set; }
    public Members Members => _members;
    /// <summary>On cherche qui tient la partie : mieux vaut ne rien poser ni prendre pendant ce temps.</summary>
    public bool Migrating => _takeover is not null;
    /// <summary>La partie est perdue : la raison à afficher.</summary>
    public string? Lost { get; private set; }

    /// <summary>La session a changé : le jeu s'y branche.</summary>
    public event Action<Session>? Switched;
    public event Action<string>? Notice;
    /// <summary>Une séparation possible commence (voir <see cref="Bag.StartSplit"/>).</summary>
    public event Action? SplitStarted;
    /// <summary>Une autre partie du même monde existe peut-être : nos gestes sont notés à part.</summary>
    public bool Provisional => _splitSince is not null || Session is HostSession { Missing.Count: > 0 };

    public Relay(World world, Identity identity, string name, int look, Members members, NetPaths net, string? path = null)
    {
        (_world, _identity, _name, _look, _members, _net, _path) = (world, identity, name, look, members, net, path);
        _watch = new RivalWatch(net);
        // Seulement à l'ouverture du monde : ensuite, on ne vient pas interrompre qui joue seul.
        _visitUntil = DateTime.UtcNow + TimeSpan.FromTicks(Math.Max(net.Watch.Ticks * 12, net.OnlineWatch.Ticks * 4));
        if (path is not null) _plan = SuccessionFile.Load(path);
        if (_plan?.WorldId != WorldId) _plan = null;
        if (_plan is not null) Remember(_plan);
    }

    private string WorldId => _world.Storage?.Meta.Id ?? "";

    /// <summary>La partie qu'on vient d'ouvrir ou de rejoindre.</summary>
    public void Start(Session session)
    {
        // On ouvre ou rejoint à la main pendant qu'on cherchait : la recherche s'arrête.
        _takeover?.Dispose();
        _takeover = null;
        Session = session;
        Lost = null;
        switch (session)
        {
            case HostSession host:
                // Un monde hébergé après une relève garde son numéro.
                if (_plan is not null) host.Epoch = Math.Max(host.Epoch, _plan.Epoch);
                Prepare(host);
                break;
            case ClientSession client:
                Prepare(client);
                break;
        }
    }

    private void Prepare(HostSession host)
    {
        host.ListenPort = host.Port;
        host.OnlineId = OnlineId;
        host.Rules = _net.Link;
    }

    private void Prepare(ClientSession client)
    {
        client.PlanReceived += OnPlan;
        client.Announce(_net.Port, _announced = OnlineId);
    }

    private string OnlineId => _net.Online is { Ready: true } online ? online.UserId : "";

    private void Remember(Succession? plan)
    {
        if (plan is null || ReferenceEquals(plan, _seen)) return;
        _seen = plan;
        foreach (var peer in plan.Everyone) _known[peer.Key] = peer;
    }

    private List<Peer> Known() =>
        _known.Values.Where(p => p.Key != _identity.PublicKey && _members.Contains(p.Key)).ToList();

    private void OnPlan(Succession plan, IReadOnlyList<Member> members)
    {
        _plan = plan;
        Remember(plan);
        _members.Merge(members);
    }

    /// <summary>Ce que notre partie annonce d'elle (pour la fiche de notre salon).</summary>
    public Dictionary<string, string> Card() => Session is HostSession host
        ? new()
        {
            ["EP"] = host.Epoch.ToString(), ["N"] = (host.LiveGuests + 1).ToString(), ["W"] = Claim.Tag(WorldId).ToString(),
            // Change tant que nous sommes là : un vieux salon oublié, lui, ne bouge plus.
            ["T"] = (Environment.TickCount64 / Math.Max(1, (long)(_net.OnlineWatch.TotalMilliseconds * 2 / 3))).ToString(),
        }
        : [];

    public void Update()
    {
        if (_disposed || Lost is not null) return;
        // La connexion à Internet peut aboutir après le début de la partie.
        if (Session is HostSession open) open.OnlineId = OnlineId;
        else if (Session is ClientSession { Ended: null, Welcome: not null } guest && OnlineId != _announced)
            guest.Announce(_net.Port, _announced = OnlineId);
        if (_takeover is not null)
        {
            Advance();
            return;
        }
        switch (Session)
        {
            case ClientSession { Ended: { } reason } client:
                Orphaned(client, reason);
                break;
            case HostSession host:
                WatchFrom(host);
                break;
            case null when _plan is not null && DateTime.UtcNow < _visitUntil:
                // On joue seul un monde qu'on hébergeait : quelqu'un a-t-il pris la suite ?
                Visit(new Claim(0, _plan.Epoch, _identity.PublicKey, Claim.Tag(WorldId)), Known());
                break;
        }
    }

    private void Orphaned(ClientSession client, string reason)
    {
        var plan = client.Plan ?? _plan;
        if (client.Loss == Loss.None || plan is null || plan.WorldId != WorldId || WorldId.Length == 0)
        {
            Lost = reason;
            return;
        }
        _plan = plan;
        var clean = client.Loss == Loss.Goodbye;
        // Sans au revoir, l'autre côté continue peut-être : on note ce qu'on fait à partir de maintenant.
        if (client.Loss == Loss.Cut)
        {
            _splitSince = client.HeardUtcMs;
            SplitStarted?.Invoke();
        }
        // Un au revoir ordinaire : tout le monde repart du même point.
        else if (client.Redirect is null) _splitSince = null;
        if (client.Redirect is { } rival)
        {
            // L'hôte nous envoie chez la partie qui l'emporte (et revient à lui si elle ne répond pas).
            _splitSince = client.SplitSince ?? _splitSince;
            plan = plan with { Next = [rival, plan.Host] };
            clean = true;
        }
        Take(plan, clean, client.Redirect is null);
        Say(clean ? "L'hôte est parti : la partie continue, un instant…" : "Liaison avec l'hôte perdue : on se retrouve, un instant…");
    }

    private void Take(Succession plan, bool clean, bool mayOpen)
    {
        var epoch = plan.Epoch + 1;
        _takeover = new Takeover(plan, _identity, _name, _look, clean, _net,
            () => mayOpen ? Open(epoch) : null, _members.Contains);
    }

    private HostSession? Open(int epoch)
    {
        try
        {
            var host = new HostSession(_world, _name, HostSession.NewCode(), _net.Listen, _net.Port, _identity, _members, _look)
            {
                Epoch = epoch,
            };
            return host;
        }
        catch (System.Net.Sockets.SocketException) { return null; }
    }

    private void Advance()
    {
        _takeover!.Update();
        if (!_takeover.Done) return;
        var done = _takeover;
        _takeover = null;
        if (done.Hosting is { } host)
        {
            // On connaît ceux qui devraient nous rejoindre : s'ils sont ailleurs, on les cherchera.
            foreach (var peer in _plan!.Everyone.Where(p => p.Key != _identity.PublicKey && _members.Contains(p.Key)))
                if (!done.Clean || peer.Key != _plan.Host.Key)
                    host.Expect(peer.Key);
            BecomeHost(host);
        }
        else if (done.Joined is { } client)
        {
            _gaveWay = null;
            // La partie est ailleurs : ce n'est plus à ce monde de la chercher à sa prochaine ouverture.
            Forget();
            Session = client;
            // Les abonnés d'abord : l'hôte répond aussitôt à la liste de nos chunks.
            Switched?.Invoke(client);
            client.Attach(_world, _splitSince);
            Prepare(client);
            Say($"Tu es chez {client.Welcome!.HostName} : la partie continue.");
        }
        else
        {
            done.Dispose();
            // La partie rivale ne répond pas : on rouvre la nôtre.
            if (_gaveWay is { } epoch && Open(epoch) is { } again)
            {
                _gaveWay = null;
                BecomeHost(again);
                return;
            }
            // On jouait seul : on continue seul, sans chercher davantage.
            if (Session is null) _plan = null;
            else Lost = "Impossible de retrouver la partie. Ta copie du monde est gardée.";
        }
    }

    private void BecomeHost(HostSession host)
    {
        Session = host;
        Prepare(host);
        Switched?.Invoke(host);
        Say("C'est toi qui héberges maintenant.");
    }

    private void WatchFrom(HostSession host)
    {
        if (host.Missing.Count > 0 != _doubt)
        {
            _doubt = !_doubt;
            // Après une coupure subie comme invité, la séparation est déjà en cours.
            if (_doubt && _splitSince is null) SplitStarted?.Invoke();
        }
        // Seulement après un doute : quelqu'un est parti sans au revoir, ou nous avons pris la suite.
        Remember(host.LastPlan);
        Keep(host);
        if (host.HandOverTo is { } successor)
        {
            HandOver(host, successor);
            return;
        }
        if (host.Missing.Count == 0) return;
        var targets = Known().Where(p => !host.Has(p.Key)).ToList();
        var mine = new Claim(host.LiveGuests + 1, host.Epoch, _identity.PublicKey, Claim.Tag(WorldId));
        if (_watch.Update(targets, mine) is not { } rival) return;
        _splitSince = host.MissingSinceUtcMs;
        // Nos invités nous suivent chez eux.
        host.Farewell(rival, _splitSince);
        host.Dispose();
        _gaveWay = host.Epoch;
        _plan = new Succession(host.Epoch, WorldId, rival, [rival]);
        Take(_plan, clean: true, mayOpen: false);
        Say($"{rival.Name} tient aussi ce monde : vos parties se rejoignent…");
    }

    /// <summary>
    /// Notre liaison est durablement mauvaise : on dit au revoir comme un hôte qui part (le successeur est en
    /// tête de liste et possède tout le monde), puis on le rejoint comme un invité.
    /// </summary>
    private void HandOver(HostSession host, Peer successor)
    {
        host.ShareFarm();
        host.TellHandOver(successor.Name);
        var plan = host.Plan();
        host.Farewell();
        host.Dispose();
        _plan = plan;
        Remember(plan);
        // Si personne n'arrive à ouvrir, on rouvre.
        _gaveWay = host.Epoch;
        _splitSince = null;
        Take(plan, clean: true, mayOpen: false);
        Say($"Ta liaison faiblit : {successor.Name} prend le relais, un instant…");
    }

    private string _kept = "";

    /// <summary>Écrit tout de suite qui pourrait prendre la suite : un plantage ne prévient pas.</summary>
    private void Keep(HostSession host)
    {
        if (_path is null || host.LastPlan is not { Next.Count: > 0 } plan) return;
        var others = Known().Take(Protocol.MaxPlayers).ToList();
        var shown = string.Join('|', others) + plan.Epoch;
        if (shown == _kept || others.Count == 0) return;
        _kept = shown;
        SuccessionFile.Save(_path, plan with { Next = others });
    }

    private void Visit(Claim mine, List<Peer> targets)
    {
        if (_watch.Update(targets, mine) is not { } rival) return;
        _plan = _plan! with { Next = [rival] };
        Take(_plan, clean: true, mayOpen: false);
        Say($"{rival.Name} héberge ce monde : on les rejoint…");
    }

    private void Say(string text) => Notice?.Invoke(text);

    private void Forget()
    {
        if (_path is not null) File.Delete(_path);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _takeover?.Dispose();
        _takeover = null;
        // L'hôte garde la liste : en rouvrant ce monde, il saura chez qui la partie continue.
        if (_path is not null && Session is HostSession host)
        {
            Remember(host.LastPlan);
            // Parti avec du monde dans la partie (ou coupé d'eux) : elle va continuer sans nous.
            if ((host.GuestCount > 0 || host.Missing.Count > 0) && Known() is { Count: > 0 } others)
                SuccessionFile.Save(_path, host.Plan() with { Next = others.Take(Protocol.MaxPlayers).ToList() });
            else Forget();
        }
        Session?.Dispose();
    }
}
