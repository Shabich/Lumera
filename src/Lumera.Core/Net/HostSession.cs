using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Lumera.Core.Net;

/// <summary>L'hôte arbitre : il vérifie chaque demande, l'applique à son monde puis la transmet.</summary>
public sealed class HostSession : Session
{
    private sealed class Guest(ILink link)
    {
        public readonly ILink Link = link;
        /// <summary>Arrivé par Internet : le code d'invitation ne suffit pas, il faut être membre ou ami.</summary>
        public bool Outside;
        public Veilleur? Player;
        /// <summary>Où le joindre s'il prend la relève ; null tant qu'il ne l'a pas dit.</summary>
        public Peer? Reach;
        /// <summary>Il a eu tout le monde au moins une fois : bon successeur.</summary>
        public bool Complete;
        public readonly LinkMeter Meter = new();
        /// <summary>Depuis quand il est entré (horloge de la partie).</summary>
        public double Entered;
        /// <summary>Quand il s'est couché pour la dernière fois.</summary>
        /// <summary>Date de la version de chaque chunk que possède l'invité (absent = terrain généré).</summary>
        public readonly Dictionary<ChunkPos, long> Has = [];
        public readonly HashSet<ChunkPos> Wanted = [], Asked = [];
        public readonly Dictionary<ChunkPos, List<(BlockPos, Block, int, bool)>> Deferred = [];
        public bool ManifestDone;
        public readonly byte[] Nonce = RandomNumberGenerator.GetBytes(32);
        public string Key = "";
        public DateTime Since = DateTime.UtcNow, Window = DateTime.UtcNow, Heard = DateTime.UtcNow;
        public int Count;
        public readonly ChatLimiter Talk = new();
        public bool Gone;
        /// <summary>Chunks à lui envoyer, le plus proche à la fin ; recalculé de temps en temps.</summary>
        public readonly List<ChunkPos> Behind = [];
        public ChunkPos ScanAt;
        public long ScanTick;
        /// <summary>Un chunk non chargé qu'un fil secondaire est en train de préparer.</summary>
        public Task<(long Date, byte[] Message)>? Loading;
        public ChunkPos LoadingPos;
        public long LoadingDate;
    }

    private const int SyncRadius = 10;
    /// <summary>Temps maximum par image pour lire les demandes, puis pour préparer les chunks.</summary>
    private const double MessageBudgetMs = 3, SyncBudgetMs = 2;
    private int _turn;
    private bool _scanned;
    private const double Reach = 9;

    private readonly World _world;
    private readonly TcpListener _listener;
    private readonly List<Guest> _guests = [];
    /// <summary>Autres portes d'entrée que le réseau local (par exemple Internet).</summary>
    private readonly List<ILinkSource> _sources = [];
    private readonly Dictionary<ChunkPos, long> _dates;
    private bool _backedUp;
    private readonly Veilleur _self;
    private int _nextId = 1;
    private DateTime _lastTime;

    public string Code { get; }
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public int GuestCount => _guests.Count(g => g.Player is not null);
    public override bool Connected => GuestCount > 0;

    private readonly Identity _identity;

    public Members Members { get; }
    /// <summary>Notre clé publique.</summary>
    public string Key => _identity.PublicKey;

    public HostSession(World world, string name, string code, IPAddress address, int port,
        Identity? identity = null, Members? members = null, int look = 0)
    {
        _identity = identity ?? Identity.Create();
        Members = members ?? new Members();
        Members.Add(_identity.PublicKey, Protocol.CleanName(name));
        _world = world;
        Code = code;
        _self = new Veilleur { Id = 0, Name = Protocol.CleanName(name), Look = look };
        _dates = world.ModifiedIndex();
        _listener = new TcpListener(address, port);
        _listener.Start();
        ListenPort = Port;
    }

    /// <summary>Combien de relèves ce monde a connues depuis que la partie est ouverte.</summary>
    public int Epoch { get; set; }
    /// <summary>Ce qu'il faut pour nous retrouver.</summary>
    public int ListenPort { get; set; }
    public string OnlineId { get; set; } = "";

    private readonly HashSet<string> _missing = [];
    /// <summary>Ceux qui sont partis sans au revoir (ou qu'on attend après une relève).</summary>
    public IReadOnlyCollection<string> Missing => _missing;
    /// <summary>Depuis quand le premier d'entre eux manque.</summary>
    public long MissingSinceUtcMs { get; private set; }
    public bool Has(string key) => _guests.Any(g => g.Player is not null && g.Key == key);

    /// <summary>On attend ce joueur : tant qu'il n'est pas là, on regarde s'il n'est pas ailleurs.</summary>
    public void Expect(string key, long? sinceUtcMs = null)
    {
        if (_missing.Count == 0) MissingSinceUtcMs = sinceUtcMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        _missing.Add(key);
    }

    /// <summary>
    /// Ceux qui sont vraiment encore là : au réveil d'une veille, les liaisons mortes ne comptent pas quand
    /// on se compare à une autre partie.
    /// </summary>
    public int LiveGuests => _guests.Count(g => g.Player is not null && !g.Link.Closed &&
        DateTime.UtcNow - g.Heard < TimeSpan.FromSeconds(10));

    private string WorldId => _world.Storage?.Meta.Id ?? "";
    /// <summary>La dernière liste de relève envoyée.</summary>
    public Succession? LastPlan { get; private set; }
    private string _planShown = "";
    private DateTime _lastPlanTime;

    /// <summary>
    /// Qui prend la suite, dans l'ordre : celui à qui on s'apprête à passer la main, puis ceux qui ont toute la
    /// copie, les mieux reliés d'abord (par rangs larges), puis le plus ancien arrivé. L'ordre bouge donc peu.
    /// </summary>
    public Succession Plan() => new(Epoch, WorldId,
        new Peer(_identity.PublicKey, _self.Name, "", ListenPort, OnlineId),
        _guests.Where(g => g.Player is not null && g.Reach is not null)
            .OrderByDescending(g => g.Key == _preferred).ThenByDescending(g => g.Complete)
            .ThenBy(g => g.Meter.Rank).ThenBy(g => g.Player!.Id).Select(g => g.Reach!).ToList());

    private LinkRules _rules = new();
    private Degradation _degradation = new(new LinkRules());
    /// <summary>Quand juger la liaison, et passer la main.</summary>
    public LinkRules Rules
    {
        get => _rules;
        set => (_rules, _degradation) = (value, new Degradation(value));
    }

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastPoll, _judged;
    private string _preferred = "";
    private double _preferredSince;
    /// <summary>Notre liaison est durablement mauvaise : à qui passer la main, maintenant. Null sinon.</summary>
    public Peer? HandOverTo { get; private set; }

    private void Measure()
    {
        var now = _clock.Elapsed.TotalSeconds;
        // Nous-mêmes figés (veille, gros chargement) : les réponses en attente ne disent rien de la liaison.
        var stalled = now - _lastPoll > 1;
        _lastPoll = now;
        if (stalled)
        {
            foreach (var guest in _guests) guest.Meter.Forget();
            _degradation.Reset();
        }
        foreach (var guest in _guests)
            if (guest.Player is not null && guest.Meter.Ask(now, Rules.PingSeconds) is { } question)
                guest.Link.Send(Protocol.Build(Msg.Ping, w => w.Write(question)));
        if (now - _judged < Math.Min(0.5, Rules.PingSeconds)) return;
        _judged = now;
        HandOverTo = null;
        // Un nouvel arrivant reçoit le monde : sa liaison est chargée, on ne le compte pas encore.
        var delays = _guests.Where(g => g.Player is not null && g.Meter.Measured && now - g.Entered > Math.Min(60, Rules.Warmup))
            .Select(g => g.Meter.Delay(now)).ToList();
        var warm = now > (Epoch == 0 ? Rules.Warmup : Rules.WarmupAfterChange);
        var next = _degradation.Update(delays, now) && warm && _missing.Count == 0 && SamePath()
            ? _guests.Where(g => g.Player is not null && g.Reach is not null && g.Meter.Measured && Synced(g))
                .OrderBy(g => g.Meter.Delay(now)).FirstOrDefault()
            : null;
        if (next is null)
        {
            _preferred = "";
            return;
        }
        // D'abord annoncer le nouvel ordre : même celui qui manquerait notre au revoir saura chez qui aller.
        // Celui qu'on a choisi reste choisi tant qu'il convient : les petites variations ne comptent pas.
        if (_guests.FirstOrDefault(g => g.Key == _preferred && g.Reach is not null) is { } chosen)
        {
            if (now - _preferredSince >= Rules.NoticeSeconds && Synced(chosen) && chosen.Link.Waiting == 0)
                HandOverTo = chosen.Reach;
        }
        else (_preferred, _preferredSince) = (next.Key, now);
    }

    /// <summary>Il a toute la dernière version du monde : rien ne se perdrait s'il la reprenait.</summary>
    private bool Synced(Guest guest) =>
        guest.ManifestDone && guest.Complete && guest.Wanted.Count == 0 && guest.Asked.Count == 0 && guest.Loading is null &&
        guest.Deferred.Count == 0 && _dates.All(d => guest.Has.GetValueOrDefault(d.Key) >= d.Value);

    /// <summary>
    /// On ne passe la main que si le successeur est sûrement joignable par tous : tout le monde par Internet, ou
    /// tout le monde sur le même réseau local.
    /// </summary>
    private bool SamePath()
    {
        var players = _guests.Where(g => g.Player is not null).ToList();
        return players.All(g => g.Link is Connection direct && IsLocal(direct.RemoteAddress)) ||
            OnlineId.Length > 0 && players.All(g => g.Link is PeerLink && g.Reach is { OnlineId.Length: > 0 });
    }

    public static bool IsLocal(string address)
    {
        if (!IPAddress.TryParse(address, out var ip)) return false;
        if (IPAddress.IsLoopback(ip)) return true;
        var b = ip.GetAddressBytes();
        return b.Length == 4
            ? b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] is >= 16 and < 32 || b[0] == 169 && b[1] == 254
            : ip.IsIPv6LinkLocal || (b[0] & 0xFE) == 0xFC;
    }

    /// <summary>Annonce pourquoi on part ; <see cref="Farewell"/> suit.</summary>
    internal void TellHandOver(string name)
    {
        var text = $"La liaison de l'hôte faiblit : {name} prend le relais.";
        Broadcast(Protocol.Build(Msg.Say, w => w.Write(text)));
    }

    private void SharePlan()
    {
        var plan = Plan();
        var shown = string.Join('|', plan.Everyone.Select(p => p.ToString()).Concat(Members.All.Select(m => m.ToString())));
        if (shown == _planShown && DateTime.UtcNow - _lastPlanTime < TimeSpan.FromSeconds(5)) return;
        (_planShown, _lastPlanTime, LastPlan) = (shown, DateTime.UtcNow, plan);
        Broadcast(Protocol.Build(Msg.Plan, w =>
        {
            plan.Write(w);
            w.WriteMembers(Members.All);
        }));
        // Les animaux d'élevage aussi : le successeur doit tous les connaître.
        ShareFarm();
    }

    private bool _left;

    /// <summary>
    /// Dit au revoir : la relève peut commencer tout de suite. <paramref name="rival"/> : la partie que nos
    /// invités doivent rejoindre à la place d'une relève.
    /// </summary>
    public void Farewell(Peer? rival = null, long? splitSince = null)
    {
        if (_left) return;
        _left = true;
        var plan = Plan();
        LastPlan = plan;
        // La dernière liste d'abord : un objet ramassé à l'instant ne doit pas revenir chez le successeur.
        ShareDrops(all: true);
        // Puis ils ne sont plus à nous : deux copies du monde ne les gardent jamais.
        if (plan.Next.Count > 0) Drops?.Clear();
        var message = Protocol.Build(Msg.Goodbye, w =>
        {
            plan.Write(w);
            w.Write(rival is not null);
            if (rival is null) return;
            rival.Write(w);
            w.Write(splitSince ?? 0);
        });
        var guests = _guests.Where(g => g.Player is not null).ToList();
        foreach (var guest in guests)
        {
            guest.Link.Send(message);
            guest.Link.CloseAfterSending();
            _guests.Remove(guest);
        }
        // Le programme va peut-être se fermer : on laisse au message le temps de partir.
        if (guests.Count == 0) return;
        var until = DateTime.UtcNow + TimeSpan.FromMilliseconds(500);
        while (DateTime.UtcNow < until && guests.Any(g => g.Link.Waiting > 0)) Thread.Sleep(5);
        Thread.Sleep(30);
    }

    /// <summary>Pour les essais : la partie disparaît sans prévenir.</summary>
    public void Abandon()
    {
        _left = true;
        Dispose();
    }

    /// <summary>
    /// Accepte aussi les veilleurs qui arrivent par ce chemin (Internet) : membres du monde et amis seulement.
    /// La session le ferme avec elle.
    /// </summary>
    public void Listen(ILinkSource source) => _sources.Add(source);

    /// <summary>Une identité de confiance (un ami) entre sans code d'invitation.</summary>
    public Func<string, bool>? Trusted { get; set; }

    /// <summary>Code d'invitation sans caractères ambigus.</summary>
    public static string NewCode() =>
        new(RandomNumberGenerator.GetItems<char>("ABCDEFGHJKMNPQRSTUVWXYZ23456789", 8));

    /// <summary>Tout le monde doit rester couché ce temps avant que le matin vienne.</summary>
    public const long SleepMs = 3000;
    private long? _allDown;
    private double _timeOfDay;

    /// <summary>Tout le monde dort : le matin peut venir.</summary>
    public event Action? Slept;

    /// <summary>L'hôte se couche dans ce lit, ou se lève.</summary>
    public override void Lie(BlockPos? bed)
    {
        if (bed == SelfBed || bed is { } wanted && !CanLie(wanted, null)) return;
        SelfBed = _self.Bed = bed;
        Broadcast(LieMessage(0, bed));
        CountSleepers();
    }

    /// <summary>Il fait nuit, le lit est entier et personne d'autre n'y est.</summary>
    private bool CanLie(BlockPos bed, Guest? who) =>
        Beds.IsNight(_timeOfDay) && Beds.FootOf(x => _world.GetBlock(x), bed) == bed &&
        (who is null || _self.Bed != bed) && _guests.All(g => g == who || g.Player?.Bed != bed);

    private static byte[] LieMessage(int id, BlockPos? bed) =>
        Protocol.Build(Msg.Lie, w => { w.Write(id); w.WriteBed(bed); });

    /// <summary>Met quelqu'un debout ; <paramref name="guest"/> null : l'hôte.</summary>
    private void Wake(Guest? guest)
    {
        var player = guest?.Player ?? _self;
        player.Bed = null;
        if (guest is null) SelfBed = null;
        // Lui aussi doit l'apprendre : il se croit encore couché.
        Broadcast(LieMessage(guest is null ? 0 : player.Id, null));
    }

    private IEnumerable<Guest?> Everybody() => _guests.Where(g => g.Player is not null).Append(null);

    private void Tell(string text)
    {
        Broadcast(Protocol.Build(Msg.Say, w => w.Write(text)));
        OnNotice(text);
    }

    /// <summary>« 1/3 joueurs dorment » : à chaque fois que quelqu'un se couche, se lève, arrive ou part.</summary>
    private void CountSleepers()
    {
        var all = Everybody().ToList();
        var asleep = all.Count(g => (g?.Player ?? _self).Bed is not null);
        if (asleep > 0 && all.Count > 1) Tell(Beds.Status(asleep, all.Count));
    }

    private void CheckBeds()
    {
        var all = Everybody().ToList();
        var woken = false;
        foreach (var g in all)
            // Le jour venu, ou le lit cassé sous lui : debout.
            if ((g?.Player ?? _self).Bed is { } bed && (!Beds.IsNight(_timeOfDay) || Beds.FootOf(x => _world.GetBlock(x), bed) != bed))
            {
                Wake(g);
                woken = true;
            }
        if (woken) CountSleepers();
        if (all.Any(g => (g?.Player ?? _self).Bed is null))
        {
            _allDown = null;
            return;
        }
        var now = Environment.TickCount64;
        _allDown ??= now;
        if (now - _allDown < SleepMs) return;
        _allDown = null;
        foreach (var g in all) Wake(g);
        Tell("Tout le monde dort : voici le matin.");
        // La nouvelle heure part à la prochaine image.
        _lastTime = DateTime.MinValue;
        Slept?.Invoke();
    }

    public override void Poll(double timeOfDay)
    {
        // La partie vient d'être fermée (on en rejoint une autre) : plus rien à faire.
        if (_left) return;
        _timeOfDay = timeOfDay;
        while (_listener.Pending())
        {
            var client = _listener.AcceptTcpClient();
            if (_guests.Count >= Protocol.MaxPlayers + 2) client.Close();
            else Greet(new Connection(client, Protocol.MaxFromGuest));
        }
        foreach (var source in _sources)
            while (source.TryAccept(out var link))
                if (_guests.Count >= Protocol.MaxPlayers + 2) link.Dispose();
                else Greet(link, outside: true);

        var reading = Stopwatch.GetTimestamp();
        var syncing = 0.0;
        var sent = 0;
        _scanned = false;
        var guests = _guests.ToArray();
        _turn++;
        for (var n = 0; n < guests.Length; n++)
        {
            // Chacun son tour en premier : quand le temps manque, ce n'est pas toujours le même qui attend.
            var guest = guests[(n + _turn) % guests.Length];
            for (var i = 0; i < 100 && !guest.Gone; i++)
            {
                // Au moins un message par ami et par image ; les autres attendent dans la file.
                if (i > 0 && Stopwatch.GetElapsedTime(reading).TotalMilliseconds > MessageBudgetMs) break;
                if (!guest.Link.TryReceive(out var message)) break;
                guest.Heard = DateTime.UtcNow;
                try { Handle(guest, message, timeOfDay); }
                catch (Exception e) when (e is InvalidDataException or EndOfStreamException or IOException or FormatException) { Drop(guest); }
            }
            // Pas encore entré : 10 s pour se présenter. Ensuite, un Mac en veille ou un Wi-Fi coupé
            // ne ferme rien : sans nouvelles depuis longtemps, on libère sa place.
            var silent = guest.Player is null ? DateTime.UtcNow - guest.Since > TimeSpan.FromSeconds(10)
                : DateTime.UtcNow - guest.Heard > Protocol.Silence;
            if (!guest.Gone && (guest.Link.Closed || silent)) Drop(guest);
            if (!guest.Gone && guest.Player is not null)
            {
                var started = Stopwatch.GetTimestamp();
                Sync(guest, syncing, ref sent);
                syncing += Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            }
        }

        if (DateTime.UtcNow - _lastTime > TimeSpan.FromSeconds(2))
        {
            _lastTime = DateTime.UtcNow;
            Broadcast(Protocol.Build(Msg.Time, w => { w.Write(timeOfDay); w.Write(Rain); w.Write(_world.SailTime); }));
        }
        Measure();
        CheckBeds();
        SharePlan();
        if (_clock.Elapsed.TotalSeconds - _dropsSent >= 0.15) ShareDrops();
        ShareCarts();
    }

    /// <summary>Les objets par terre de ce monde (le jeu de l'hôte les fait vivre).</summary>
    public DroppedItems? Drops { get; set; }
    private double _dropsSent;
    private int _dropsVersion = -1;

    /// <summary>Vrai si quelqu'un peut reprendre la partie : les objets au sol sont alors pour lui, pas pour notre sauvegarde.</summary>
    public bool HandsDrops => Plan().Next.Count > 0;

    /// <summary>Envoie les objets par terre quand ils changent, et de temps en temps pour les nouveaux venus.</summary>
    private void ShareDrops(bool all = false)
    {
        if (Drops is not { } drops) return;
        var now = _clock.Elapsed.TotalSeconds;
        if (!all && drops.Version == _dropsVersion && now - _dropsSent < 2) return;
        (_dropsVersion, _dropsSent) = (drops.Version, now);
        Broadcast(Protocol.Build(Msg.Drops, w => w.WriteDrops(drops.All)));
    }

    private void Greet(ILink link, bool outside = false)
    {
        var guest = new Guest(link) { Outside = outside };
        _guests.Add(guest);
        guest.Link.Send(Protocol.Build(Msg.Challenge, w =>
        {
            w.WriteBytes(guest.Nonce);
            // Ce qui permet de départager deux parties du même monde.
            w.Write(Epoch);
            w.Write((byte)(LiveGuests + 1));
            w.Write(Claim.Tag(WorldId));
            w.Write(Claim.Tag(_identity.PublicKey));
        }));
    }

    private void Handle(Guest guest, byte[] message, double timeOfDay)
    {
        // Limite le nombre de demandes par seconde.
        if (DateTime.UtcNow - guest.Window > TimeSpan.FromSeconds(1)) (guest.Window, guest.Count) = (DateTime.UtcNow, 0);
        if (++guest.Count > 200) { Drop(guest); return; }

        using var r = new BinaryReader(new MemoryStream(message));
        var type = (Msg)r.ReadByte();
        if (guest.Player is null)
        {
            if (type != Msg.Hello) Drop(guest);
            else Welcome(guest, r, timeOfDay);
            return;
        }

        switch (type)
        {
            case Msg.Edit:
                var at = r.ReadPos();
                var wanted = r.ReadBlock();
                // Avec quoi le bloc est cassé (-1 : rien à faire tomber), et si la récolte est double.
                var tool = r.ReadInt32();
                var lucky = r.ReadBoolean();
                // Le chunk attend encore la version plus récente de l'invité : on appliquera après.
                if (guest.Wanted.Contains(at.Chunk))
                {
                    if (!guest.Deferred.TryGetValue(at.Chunk, out var list)) guest.Deferred[at.Chunk] = list = [];
                    if (list.Count < 512) list.Add((at, wanted, tool, lucky));
                }
                else Edit(guest, at, wanted, tool, lucky);
                break;
            case Msg.CartAct:
                CartRequest(guest, r);
                break;
            case Msg.Open or Msg.Deposit or Msg.Take:
                ChestRequest(guest, type, r);
                break;
            case Msg.Sign:
                var board = r.ReadPos();
                var written = r.ReadString();
                if (Reaches(guest, board) && _world.SetSign(board, written))
                {
                    OnBlock(board);
                    PublishSign(board);
                }
                break;
            case Msg.Tend:
                var bed = r.ReadPos();
                if (!Reaches(guest, bed)) break;
                if (Growth.Fertilize(_world, bed, _random) is { } tended)
                    foreach (var spot in tended)
                    {
                        OnBlock(spot);
                        Publish(spot);
                    }
                // Rien à faire pousser ici : la rosée lui revient.
                else guest.Link.Send(GiveMessage(Items.Rosee, 1));
                break;
            case Msg.Farm:
                Farm?.Merge(r.ReadFarm());
                ShareFarm();
                break;
            case Msg.Legends:
                Legends?.Merge(r.ReadLegends());
                ShareFarm();
                break;
            case Msg.Interact:
                int creature = r.ReadInt32(), offered = r.ReadInt32();
                // Seul le cavalier d'un basilic peut pétrifier.
                if (offered == Wildlife.PetrifyGesture && guest.Player!.Mounting.Ride != Species.Basilic) break;
                var result = Interact?.Invoke(guest.Player!, creature, offered) ?? default;
                // L'invité a déjà sorti son offrande : on la lui rend si elle n'a pas servi.
                // Un coup n'est pas un objet : rien à rendre.
                if (result.Refund && offered > 0) guest.Link.Send(GiveMessage(offered, 1));
                if (result.Count > 0) guest.Link.Send(GiveMessage(result.Item, result.Count));
                GiveLoot(guest, result);
                if (result.Message is { } text) guest.Link.Send(Protocol.Build(Msg.Say, w => w.Write(text)));
                ShareFarm();
                break;
            case Msg.Grab:
                int wantedDrop = r.ReadInt32(), room = r.ReadInt32();
                if (room is <= 0 or > 64) throw new InvalidDataException("Ramassage invalide.");
                // Trop loin, trop tôt ou déjà pris par un autre : rien. Un peu de marge pour le retard de la liaison.
                if (Drops?.Find(wantedDrop) is not { } lying ||
                    !DroppedItems.InReach(lying, guest.Player!.X, guest.Player.Y, guest.Player.Z, slack: 1) ||
                    Drops.Take(wantedDrop, room) is not { } grabbed) break;
                guest.Link.Send(Protocol.Build(Msg.Grabbed, w =>
                {
                    w.Write(grabbed);
                    w.WriteOrigin(lying.Origin);
                }));
                break;
            case Msg.Throw:
                var thrown = r.ReadStack();
                var toward = new System.Numerics.Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                if (!float.IsFinite(toward.LengthSquared())) throw new InvalidDataException("Jet invalide.");
                // Le départ vient de la position connue, jamais du message.
                Drops?.Throw(thrown, guest.Player!.X, guest.Player.Y, guest.Player.Z, toward);
                break;
            case Msg.Lie:
                var wish = r.ReadBed();
                var sleeper = guest.Player!;
                if (wish == sleeper.Bed) break;
                if (wish is { } couch && !(Reaches(guest, couch) && CanLie(couch, guest)))
                {
                    // Refusé : il se relève chez lui, et chez les autres s'il changeait de lit.
                    Wake(guest);
                    guest.Link.Send(Protocol.Build(Msg.Say, w => w.Write("Impossible de dormir dans ce lit.")));
                }
                else
                {
                    sleeper.Bed = wish;
                    Broadcast(LieMessage(sleeper.Id, wish), except: guest);
                }
                CountSleepers();
                break;
            case Msg.Spill:
                var fallen = r.ReadInt32();
                if (fallen is < 1 or > Bag.Size) throw new InvalidDataException("Sac invalide.");
                var lost = new List<Stack>(fallen);
                for (var i = 0; i < fallen; i++) lost.Add(r.ReadStack());
                // Seulement dans un monde qui le veut ; la place vient de la position connue, jamais du message.
                if (_world.Generator.Options is { Mode: GameMode.Survie, DropOnDeath: true })
                    Drops?.Scatter(lost, guest.Player!.X, guest.Player.Y, guest.Player.Z);
                break;
            case Msg.Shoot:
                var weapon = r.ReadInt32();
                var aim = new System.Numerics.Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                var charge = r.ReadSingle();
                var charm = r.ReadInt32();
                if ((weapon != Arms.Breath && (!Items.IsKnown(weapon) || Arms.Of(weapon) is not { Shoots: true } || !Enchants.IsValid(weapon, charm))) ||
                    !float.IsFinite(aim.LengthSquared()) || !float.IsFinite(charge))
                    throw new InvalidDataException("Tir invalide.");
                Fire?.Invoke(guest.Player!, weapon, aim, charge, charm);
                break;
            case Msg.Reach:
                var port = r.ReadInt32();
                var online = r.ReadString();
                if (port is <= 0 or > 65535 || online.Length > 100) throw new InvalidDataException("Adresse invalide.");
                // L'adresse vient de la liaison, jamais du message.
                guest.Reach = guest.Link switch
                {
                    Connection direct => new Peer(guest.Key, guest.Player!.Name, direct.RemoteAddress, port, online),
                    PeerLink relayed => new Peer(guest.Key, guest.Player!.Name, "", port, relayed.Peer),
                    _ => null,
                };
                break;
            case Msg.Pong:
                guest.Meter.Answer(r.ReadInt32(), _clock.Elapsed.TotalSeconds);
                break;
            case Msg.Bye:
                Drop(guest, gone: true);
                break;
            case Msg.Hit:
                int struck = r.ReadInt32(), blade = r.ReadInt32();
                Judge(guest.Player!, struck, blade);
                break;
            case Msg.Swing:
                r.ReadInt32(); // le numéro annoncé par l'invité est ignoré
                Broadcast(SwingMessage(guest.Player!.Id), except: guest);
                OnSwung(guest.Player.Id);
                break;
            case Msg.Stance:
                r.ReadInt32(); // le numéro annoncé par l'invité est ignoré
                var stance = r.ReadByte();
                if (stance > 2) throw new InvalidDataException("Posture invalide.");
                guest.Player!.Stance = stance;
                Broadcast(StanceMessage(guest.Player.Id, stance), except: guest);
                break;
            case Msg.Wear:
                r.ReadInt32(); // le numéro annoncé par l'invité est ignoré
                guest.Player!.Worn = Worn.From(r.ReadInt32()).Code;
                Broadcast(WornMessage(guest.Player.Id, guest.Player.Worn), except: guest);
                break;
            case Msg.Chat:
                var said = r.ReadString();
                // Le nom vient de la liaison, jamais du message.
                if (Chat.Clean(said) is not { } clean) break;
                if (guest.Talk.Allow(Environment.TickCount64))
                    Relay(new ChatLine(guest.Player!.Id, guest.Player.Name, clean));
                else guest.Link.Send(ChatMessage(ChatLine.System("Doucement : attends un peu avant d'écrire.")));
                break;
            case Msg.Waypoint:
                var shared = WaypointBook.Read(r);
                if (!guest.Talk.Allow(Environment.TickCount64))
                {
                    guest.Link.Send(ChatMessage(ChatLine.System("Doucement : attends un peu avant de partager.")));
                    break;
                }
                // Le nom vient de la liaison, jamais du message.
                Broadcast(WaypointMessage(guest.Player!.Name, shared), except: guest);
                OnWaypoint(guest.Player.Name, shared);
                break;
            case Msg.Fainted:
                if (guest.Talk.Allow(Environment.TickCount64)) Faint(guest.Player!);
                break;
            case Msg.Manifest:
                ReadManifest(guest, r);
                break;
            case Msg.Upload:
                Upload(guest, r.ReadBytes(message.Length - 1));
                break;
            case Msg.Move:
                r.ReadInt32(); // l'identifiant annoncé par l'invité est ignoré
                double x = r.ReadDouble(), y = r.ReadDouble(), z = r.ReadDouble();
                var yaw = r.ReadSingle();
                var held = r.ReadInt32();
                var mounting = Mounting.Read(r);
                const double limit = WorldConst.MaxChunkCoord * 16.0;
                if (!(Math.Abs(x) < limit && Math.Abs(z) < limit && y > -64 && y < 1024 && float.IsFinite(yaw)))
                    throw new InvalidDataException("Position invalide.");
                var p = guest.Player;
                (p.X, p.Y, p.Z, p.Yaw, p.Held, p.Mounting) = (x, y, z, yaw, held, mounting);
                Broadcast(MoveMessage(p.Id, x, y, z, yaw, held, mounting), except: guest);
                break;
            default:
                Drop(guest);
                break;
        }
    }

    private void Welcome(Guest guest, BinaryReader r, double timeOfDay)
    {
        var version = r.ReadString();
        var code = r.ReadString();
        var name = Protocol.CleanName(r.ReadString());
        var clock = r.ReadInt64();
        // Une autre version n'envoie pas forcément la suite : on s'arrête avant de la lire.
        var same = version == GameInfo.Version;
        var key = same ? r.ReadString() : "";
        var signature = same ? r.ReadExact(200) : [];
        var theirNonce = same ? r.ReadExact(64) : [];
        var look = same ? r.ReadInt32() : 0;
        // La signature prouve que l'invité détient la clé privée de l'identité annoncée.
        var proven = key.Length <= 200 && Identity.Verify(key, Protocol.Proof("invite", guest.Nonce), signature);
        var known = proven && Members.Contains(key);
        var member = known || proven && Trusted?.Invoke(key) == true;
        // Il revient après une coupure : son ancien personnage, resté là, s'en va.
        if (member)
            foreach (var ghost in _guests.Where(g => g != guest && g.Player is not null && g.Key == key).ToArray())
                Drop(ghost, gone: true);

        string? reason = null;
        if (!same)
            reason = $"Versions différentes (hôte {GameInfo.Version}, toi {version}). Mettez le jeu à jour.";
        else if (!proven)
            reason = "Identité invalide.";
        else if (!member && guest.Outside)
            reason = "Il faut d'abord que ton ami t'ajoute : envoie-lui une demande, qu'il l'accepte.";
        else if (!member && !CryptographicOperations.FixedTimeEquals(
                     Encoding.UTF8.GetBytes(code.ToUpperInvariant()), Encoding.UTF8.GetBytes(Code)))
            reason = "Code d'invitation incorrect.";
        else if (Math.Abs(clock - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) > Protocol.MaxClockGapMs)
            reason = "Vos horloges diffèrent de plus de 2 minutes. Réglez l'heure automatique sur les deux ordinateurs.";
        else if (GuestCount >= Protocol.MaxPlayers - 1)
            reason = "La partie est complète (8 joueurs).";

        if (reason is not null)
        {
            guest.Link.Send(Protocol.Build(Msg.Refuse, w => w.Write(reason)));
            guest.Link.CloseAfterSending();
            guest.Gone = true;
            _guests.Remove(guest);
            return;
        }

        guest.Key = key;
        _missing.Remove(key);
        // Ajouté une seule fois : la prochaine fois, plus besoin de code.
        if (!known) Members.Add(key, name);
        var player = new Veilleur { Id = _nextId++, Name = name, Look = look, X = _self.X, Y = _self.Y, Z = _self.Z };
        guest.Link.Send(Protocol.Build(Msg.Welcome, w =>
        {
            w.Write(player.Id);
            w.Write(_world.Seed);
            w.Write((byte)_world.Generator.Relief);
            w.Write(_world.Generator.Chosen is { } chosen ? System.Text.Json.JsonSerializer.Serialize(chosen) : "");
            w.Write(_self.X);
            w.Write(_self.Y);
            w.Write(_self.Z);
            w.Write(timeOfDay);
            w.Write(_world.Storage?.Meta.Id ?? "");
            w.Write(_self.Name);
            w.Write(_identity.PublicKey);
            w.WriteBytes(_identity.Sign(Protocol.Proof("hote", theirNonce)));
            w.WriteMembers(Members.All);
            w.Write(_world.SailTime);
        }));
        foreach (var other in Others.Values.Append(_self))
        {
            guest.Link.Send(JoinedMessage(other));
            if (other.Worn != 0) guest.Link.Send(WornMessage(other.Id, other.Worn));
            if (other.Bed is { } taken) guest.Link.Send(LieMessage(other.Id, taken));
        }
        Broadcast(JoinedMessage(player));
        guest.Player = player;
        guest.Entered = _clock.Elapsed.TotalSeconds;
        guest.Link.AllowUpTo(Protocol.MaxMessage);
        Others[player.Id] = player;
        Relay(ChatLine.System($"{player.Name} a rejoint le rêve."));
        CountSleepers();
    }

    private void ChestRequest(Guest guest, Msg type, BinaryReader r)
    {
        var p = r.ReadPos();
        var first = type == Msg.Open ? 0 : r.ReadInt32();
        var second = type == Msg.Deposit ? r.ReadInt32() : 0;
        var wear = type == Msg.Deposit ? r.ReadInt32() : 0;
        var enchant = type == Msg.Deposit ? r.ReadInt32() : 0;
        var player = guest.Player!;
        // Le coffre d'un navire se trouve là où le navire est.
        var (x, y, z) = _world.ChestSpot(p);
        double dx = x - player.X, dy = y - (player.Y + PlayerBody.EyeHeight), dz = z - player.Z;
        var reachable = dx * dx + dy * dy + dz * dz <= Reach * Reach && !guest.Wanted.Contains(p.Chunk);

        if (type == Msg.Deposit)
        {
            if (!Items.IsKnown(first) || second is <= 0 or > 64 || !Enchants.IsValid(first, enchant) ||
                !Durability.IsValid(first, wear, enchant)) throw new InvalidDataException("Objet invalide.");
            var left = reachable ? _world.Deposit(p, first, second, wear, enchant) : second;
            // Une seule réponse : le coffre et ce qui n'a pas tenu arrivent ensemble, ou pas du tout.
            var content = reachable && _world.ChestAt(p) is { } now ? ChestBody(p, now) : null;
            guest.Link.Send(Protocol.Build(Msg.Stored, w =>
            {
                w.Write(left > 0);
                if (left > 0) { w.Write(first); w.Write(left); w.Write(wear); w.Write(enchant); }
                content?.Invoke(w);
            }));
            if (left < second) Publish(p, contentOnly: true);
        }
        else if (type == Msg.Take && reachable && _world.Withdraw(p, first) is { } stack)
        {
            // Les objets et le coffre vidé voyagent dans le même message.
            var content = ChestBody(p, _world.ChestAt(p)!);
            guest.Link.Send(Protocol.Build(Msg.Give, w =>
            {
                w.Write(stack.Item); w.Write(stack.Count); w.Write(stack.Wear); w.Write(stack.Enchant);
                content(w);
            }));
            Publish(p, contentOnly: true);
        }
        else if (reachable && _world.ChestAt(p) is { } slots) guest.Link.Send(ChestMessage(p, slots));
        OnChest(p);
    }

    private void CartRequest(Guest guest, BinaryReader r)
    {
        var action = r.ReadByte();
        var player = guest.Player!;
        switch (action)
        {
            case 0:
                var rail = r.ReadPos();
                var yaw = r.ReadSingle();
                // Refusé : le chariot, déjà sorti de son sac, lui revient.
                if (!float.IsFinite(yaw) || !Reaches(guest, rail) || Carts?.Place(_world.Peek, rail, yaw) is null)
                    guest.Link.Send(GiveMessage(Items.Chariot, 1));
                break;
            case 1:
                // Un seul le reprend : le premier.
                var taken = r.ReadInt32();
                if (Carts?.Find(taken) is { } cart && Reaches(guest, cart.Cell) && Carts.Remove(taken))
                    guest.Link.Send(GiveMessage(Items.Chariot, 1));
                break;
            case 2:
                var id = r.ReadInt32();
                if (Carts?.Find(id) is { } seat && Reaches(guest, seat.Cell)) Carts.Board(id, player.Id);
                break;
            case 3:
                Carts?.Leave(player.Id);
                break;
            case 4:
                Carts?.Push(player.Id, r.ReadSingle());
                break;
            default:
                throw new InvalidDataException("Geste de chariot inconnu.");
        }
        _cartsSent = 0;
    }

    private double _cartsSent;
    private bool _cartsShown;

    /// <summary>Envoie les chariots quand il y en a ; une dernière liste vide quand il n'y en a plus.</summary>
    private void ShareCarts()
    {
        if (Carts is not { } carts || carts.All.Count == 0 && !_cartsShown || _clock.Elapsed.TotalSeconds - _cartsSent < 0.1) return;
        (_cartsSent, _cartsShown) = (_clock.Elapsed.TotalSeconds, carts.All.Count > 0);
        Broadcast(Protocol.Build(Msg.Carts, w => w.WriteCarts(carts.All)));
    }

    /// <summary>Retire quelqu'un de la bande ; s'il est connecté, il est déconnecté.</summary>
    public void Expel(string key)
    {
        Members.Remove(key);
        _missing.Remove(key);
        foreach (var guest in _guests.Where(g => g.Key == key).ToArray())
        {
            // Dit pourquoi : il ne doit pas se mettre à chercher un successeur.
            guest.Link.Send(Protocol.Build(Msg.Refuse, w => w.Write("Tu as été retiré de ce monde.")));
            guest.Link.CloseAfterSending();
            Drop(guest, gone: true, keepLink: true);
        }
    }

    /// <summary>Le jeu de l'hôte décide de l'effet d'un geste envers un animal.</summary>
    public Func<Veilleur, int, int, Interaction>? Interact;

    public void ShareFarm()
    {
        if (Farm is { } farm) Broadcast(FarmMessage(farm));
        // Les légendaires voyagent avec l'élevage : mêmes moments, même règle de fusion.
        if (Legends is { } legends) Broadcast(Protocol.Build(Msg.Legends, w => w.WriteLegends(legends.All)));
    }

    private static byte[] FarmMessage(Livestock farm) => Protocol.Build(Msg.Farm, w => w.WriteFarm(farm.All));

    private static byte[] GiveMessage(int item, int count, int wear = 0, int enchant = 0) =>
        Protocol.Build(Msg.Give, w => { w.Write(item); w.Write(count); w.Write(wear); w.Write(enchant); });

    private byte[] ChestMessage(BlockPos p, Stack?[] slots) => Protocol.Build(Msg.Chest, ChestBody(p, slots));

    private Action<BinaryWriter> ChestBody(BlockPos p, Stack?[] slots) => w =>
    {
        w.Write(p);
        _world.TryGet(p.Chunk, out var chunk);
        w.Write(chunk.ModifiedUtcMs);
        foreach (var s in slots) { w.Write(s?.Item ?? 0); w.Write(s?.Count ?? 0); w.Write(s?.Wear ?? 0); w.Write(s?.Enchant ?? 0); }
    };

    private void ReadManifest(Guest guest, BinaryReader r)
    {
        var count = r.ReadInt32();
        if (guest.ManifestDone || count < 0 || count > Protocol.ManifestBatch ||
            guest.Has.Count + count > Protocol.MaxManifest)
            throw new InvalidDataException("Liste de chunks invalide.");
        for (var i = 0; i < count; i++)
        {
            var pos = new ChunkPos(r.ReadInt32(), r.ReadInt32());
            var date = r.ReadInt64();
            if (!pos.InRange) throw new InvalidDataException("Chunk hors du monde.");
            if (Protocol.PlausibleDate(date)) guest.Has[pos] = date;
        }
        var complete = r.ReadBoolean();
        // Après une coupure, il dit depuis quand nos deux parties ont pu diverger.
        var since = r.BaseStream.Position < r.BaseStream.Length ? r.ReadInt64() : 0;
        if (!complete) return;
        guest.ManifestDone = true;
        var overruled = new List<ChunkPos>();
        foreach (var (pos, date) in guest.Has)
            // Changé des deux côtés pendant la séparation : notre version gagne, même plus ancienne. Seul
            // celui qui revient a alors des gestes à annuler, et rien ne se retrouve en double.
            if (since > 0 && _dates.GetValueOrDefault(pos) is var mine && mine > since && mine != date)
                overruled.Add(pos);
            else if (date > _dates.GetValueOrDefault(pos))
                guest.Wanted.Add(pos);
        foreach (var batch in overruled.Chunk(Protocol.ManifestBatch))
            guest.Link.Send(Protocol.Build(Msg.Overruled, w =>
            {
                w.Write(batch.Length);
                foreach (var p in batch) { w.Write(p.X); w.Write(p.Z); }
            }));
        foreach (var pos in overruled) guest.Has.Remove(pos);
        // Ce que l'invité a déjà, ou qu'il va recevoir de nous : notre version devient la sienne.
        var common = new List<ChunkPos>();
        foreach (var (pos, date) in _dates)
        {
            if (guest.Wanted.Contains(pos)) continue;
            OnShared(pos);
            if (guest.Has.GetValueOrDefault(pos) == date) common.Add(pos);
        }
        foreach (var batch in common.Chunk(Protocol.ManifestBatch))
            guest.Link.Send(Protocol.Build(Msg.Common, w =>
            {
                w.Write(batch.Length);
                foreach (var p in batch) { w.Write(p.X); w.Write(p.Z); }
            }));
    }

    private void Upload(Guest guest, byte[] data)
    {
        var chunk = ChunkCodec.Decode(data);
        var pos = chunk.Pos;
        if (!guest.Asked.Remove(pos) || !guest.Wanted.Remove(pos) || !Protocol.PlausibleDate(chunk.ModifiedUtcMs) ||
            chunk.Get(0, 0, 0) != Block.CoeurDuMonde)
            throw new InvalidDataException("Chunk non demandé ou invalide.");
        guest.Has[pos] = chunk.ModifiedUtcMs;
        // Toujours la version la plus récente : l'hôte a pu changer ce chunk entre-temps.
        if (chunk.ModifiedUtcMs > _dates.GetValueOrDefault(pos))
        {
            BackupOnce();
            _world.Replace(chunk);
            _dates[pos] = chunk.ModifiedUtcMs;
            OnChunk(pos);
        }
        if (guest.Deferred.Remove(pos, out var edits))
            foreach (var (at, block, tool, lucky) in edits) Edit(guest, at, block, tool, lucky);
    }

    private void BackupOnce()
    {
        if (_backedUp) return;
        _world.Backup();
        _backedUp = true;
    }

    private static byte[] JoinedMessage(Veilleur v) => Protocol.Build(Msg.Joined, w =>
    {
        w.Write(v.Id);
        w.Write(v.Name);
        w.Write(v.Look);
        w.Write(v.X);
        w.Write(v.Y);
        w.Write(v.Z);
    });

    private readonly Random _random = new();

    private bool Reaches(Guest guest, BlockPos p)
    {
        var player = guest.Player!;
        double dx = p.X + 0.5 - player.X, dy = p.Y + 0.5 - (player.Y + PlayerBody.EyeHeight), dz = p.Z + 0.5 - player.Z;
        return dx * dx + dy * dy + dz * dz <= Reach * Reach && !guest.Wanted.Contains(p.Chunk);
    }

    /// <summary>L'hôte a écrit sur un panneau (ou accepté le texte d'un invité).</summary>
    public void PublishSign(BlockPos p)
    {
        if (_world.SignAt(p) is not { } text) return;
        _world.TryGet(p.Chunk, out var chunk);
        var previous = _dates.GetValueOrDefault(p.Chunk);
        var date = chunk.ModifiedUtcMs;
        _dates[p.Chunk] = date;
        var message = Protocol.Build(Msg.Sign, w => { w.Write(p); w.Write(text); w.Write(date); });
        foreach (var guest in _guests)
        {
            if (guest.Player is null || !guest.ManifestDone) continue;
            var has = guest.Has.GetValueOrDefault(p.Chunk);
            if ((has == previous || has == date) && Near(guest.Player, p.Chunk))
            {
                guest.Link.Send(message);
                guest.Has[p.Chunk] = date;
            }
        }
    }

    /// <summary>Un invité vient de casser ce bloc (les Martelins s'en mêlent).</summary>
    public Action<BlockPos, Block>? Broke;

    private bool Creative => _world.Generator.Options.Mode == GameMode.Creatif;

    private void Edit(Guest guest, BlockPos p, Block wanted, int tool, bool lucky)
    {
        var player = guest.Player!;
        double dx = p.X + 0.5 - player.X, dy = p.Y + 0.5 - (player.Y + PlayerBody.EyeHeight), dz = p.Z + 0.5 - player.Z;
        // World.Place applique les mêmes règles que pour l'hôte (casser, poser, labourer, ouvrir…).
        var near = dx * dx + dy * dy + dz * dz <= Reach * Reach;
        // Ce que le bloc donnera se lit avant de le casser. C'est l'hôte qui le fait tomber, une seule fois.
        var before = Block.Air;
        Block? plant = null;
        Stack? framed = null;
        var spill = near && wanted == Block.Air && tool >= 0 && !Creative && Drops is not null && p.Y >= 0 && p.Y < WorldConst.Height;
        if (spill)
        {
            before = _world.GetBlock(p);
            var above = p.Offset(0, 1, 0);
            if (above.Y < WorldConst.Height && Blocks.Get(_world.GetBlock(above)).Shape == Shape.Cross) plant = _world.GetBlock(above);
            // Un cadre garni ne se casse pas : on en sort d'abord ce qu'il montre.
            if (Essentials.IsFrame(before)) framed = _world.Withdraw(p, 0);
        }
        // Un lit part en entier : l'autre moitié disparaît avec celle qu'on casse, sans rien donner.
        var half = near && wanted == Block.Air && p.Y >= 0 && p.Y < WorldConst.Height
            ? Beds.Partner(x => _world.GetBlock(x), p, _world.GetBlock(p)) : null;
        var broken = near && wanted == Block.Air && p.Y >= 0 && p.Y < WorldConst.Height ? _world.GetBlock(p) : Block.Air;
        var changed = near && _world.Place(p, wanted);
        if (changed && broken != Block.Air) Broke?.Invoke(p, broken);
        if (changed && spill && before is not (Block.Eau or Block.Lave))
        {
            Drops!.Spill(p, before, plant, framed, Items.IsKnown(tool) ? tool : 0, lucky ? 2 : 1);
            // Chacun tient son propre profil : l'invité apprend que ce minerai est bien à lui.
            if (PlayerProfile.OreXp(before) > 0)
                guest.Link.Send(Protocol.Build(Msg.Mined, w => { w.Write(p); w.Write((ushort)before); w.Write(tool); }));
        }
        else if (framed is not null)
            _world.Deposit(p, framed.Item, framed.Count, framed.Wear, framed.Enchant);
        if (changed)
        {
            OnBlock(p);
            Publish(p);
            if (wanted == Block.Air) PublishPlantAbove(p);
            if (half is { } other && _world.Place(other, Block.Air))
            {
                OnBlock(other);
                Publish(other);
            }
        }
        else
        {
            // Refusé : on renvoie à l'invité ce qu'il y a vraiment, sans toucher à la date de son chunk.
            guest.Link.Send(BlockMessage(p, 0));
            guest.Link.Send(Protocol.Build(Msg.Undone, w => w.Write(p)));
        }
    }

    /// <summary>Une plante a poussé : on le dit aux invités, sans changer la date du chunk.</summary>
    public void Grown(BlockPos p)
    {
        var message = BlockMessage(p, 0);
        foreach (var guest in _guests)
            if (guest.Player is not null && guest.ManifestDone && Near(guest.Player, p.Chunk))
                guest.Link.Send(message);
    }

    /// <summary>L'hôte a rangé ou pris quelque chose dans un coffre.</summary>
    public void LocalChest(BlockPos p) => Publish(p, contentOnly: true);

    public override void LocalEdit(BlockPos p, Block block)
    {
        Publish(p);
        if (block == Block.Air) PublishPlantAbove(p);
    }

    /// <summary>Casser un bloc emporte la plante posée dessus : il faut l'annoncer aussi.</summary>
    private void PublishPlantAbove(BlockPos p)
    {
        var above = p.Offset(0, 1, 0);
        if (above.Y < WorldConst.Height && _world.GetBlock(above) == Block.Air) Publish(above);
    }

    /// <summary>L'eau ou la lave a coulé ici : on le dit aux invités.</summary>
    public void ShareFlow(BlockPos p) => Publish(p, type: Msg.Flow);

    private byte[] BlockMessage(BlockPos p, long date, Msg type = Msg.Block)
    {
        var block = _world.GetBlock(p);
        return Protocol.Build(type, w => { w.Write(p); w.Write((ushort)block); w.Write(date); });
    }

    private void Publish(BlockPos p, bool contentOnly = false, Msg type = Msg.Block)
    {
        _world.GetBlock(p); // charge le chunk si besoin
        _world.TryGet(p.Chunk, out var chunk);
        var previous = _dates.GetValueOrDefault(p.Chunk);
        var date = chunk.ModifiedUtcMs;
        // Un seul changement peut toucher deux blocs du même chunk (bloc et plante) : même date.
        _dates[p.Chunk] = date;
        var message = contentOnly && _world.ChestAt(p) is { } slots ? ChestMessage(p, slots) : BlockMessage(p, date, type);
        foreach (var guest in _guests)
        {
            if (guest.Player is null || !guest.ManifestDone) continue;
            var has = guest.Has.GetValueOrDefault(p.Chunk);
            // À jour et proche : le bloc seul suffit. Sinon le chunk entier partira avec la fusion.
            if ((has == previous || has == date) && Near(guest.Player, p.Chunk))
            {
                guest.Link.Send(message);
                guest.Has[p.Chunk] = date;
            }
        }
    }

    private static bool Near(Veilleur v, ChunkPos pos)
    {
        var at = ChunkPos.Of((int)Math.Floor(v.X), (int)Math.Floor(v.Z));
        return Math.Abs(at.X - pos.X) <= SyncRadius && Math.Abs(at.Z - pos.Z) <= SyncRadius;
    }

    /// <summary>Fusion en arrière-plan, par petits lots, les chunks les plus proches d'abord.</summary>
    private void Sync(Guest guest, double spent, ref int sent)
    {
        if (!guest.ManifestDone || guest.Link.Waiting > 4) return;
        var v = guest.Player!;
        var at = ChunkPos.Of((int)Math.Floor(v.X), (int)Math.Floor(v.Z));
        long Distance(ChunkPos p) => (long)(p.X - at.X) * (p.X - at.X) + (long)(p.Z - at.Z) * (p.Z - at.Z);

        if (guest.Asked.Count == 0 && guest.Wanted.Count > 0)
        {
            var ask = guest.Wanted.OrderBy(Distance).Take(4).ToList();
            guest.Asked.UnionWith(ask);
            guest.Link.Send(Protocol.Build(Msg.Want, w =>
            {
                w.Write(ask.Count);
                foreach (var p in ask) { w.Write(p.X); w.Write(p.Z); }
            }));
        }

        if (guest.Loading is { } task)
        {
            if (!task.IsCompleted) return;
            guest.Loading = null;
            var pos = guest.LoadingPos;
            if (task.IsFaulted)
            {
                // Fichier abîmé : on ne le redemande pas sans fin.
                _dates.Remove(pos);
                OnNotice($"Chunk {pos} illisible : {task.Exception!.InnerException?.Message}");
            }
            else
            {
                var (date, message) = task.Result;
                // Chargé ou changé entre-temps, ou date à corriger : on repasse par le chemin ordinaire.
                if (_world.TryGet(pos, out _) || _dates.GetValueOrDefault(pos) != guest.LoadingDate)
                    guest.Behind.Add(pos);
                else if (!Protocol.PlausibleDate(date))
                {
                    _world.GetOrCreate(pos);
                    guest.Behind.Add(pos);
                }
                else
                {
                    guest.Link.Send(message);
                    guest.Has[pos] = _dates[pos] = date;
                    sent++;
                }
            }
        }

        // Parcourir tous les chunks modifiés à chaque image coûterait cher : la liste est gardée.
        var since = Environment.TickCount64 - guest.ScanTick;
        // Un seul recalcul par image, même avec sept amis.
        if (!_scanned && since >= 250 && (guest.Behind.Count == 0 || at != guest.ScanAt || since >= 1000))
        {
            _scanned = true;
            (guest.ScanAt, guest.ScanTick) = (at, Environment.TickCount64);
            guest.Behind.Clear();
            foreach (var (pos, date) in _dates)
                if (date > guest.Has.GetValueOrDefault(pos))
                    guest.Behind.Add(pos);
            guest.Behind.Sort((a, b) => Distance(b).CompareTo(Distance(a)));
        }

        if (guest.Behind.Count == 0 && guest.Loading is null && guest.Wanted.Count == 0 && since < 250) guest.Complete = true;

        var started = Stopwatch.GetTimestamp();
        for (var count = 0; count < 2 && guest.Behind.Count > 0;)
        {
            var pos = guest.Behind[^1];
            var date = _dates.GetValueOrDefault(pos);
            if (date <= guest.Has.GetValueOrDefault(pos))
            {
                guest.Behind.RemoveAt(guest.Behind.Count - 1);
                continue;
            }
            if (!_world.TryGet(pos, out var chunk))
            {
                // Lire et compresser à côté : le jeu de l'hôte ne s'arrête pas.
                guest.Behind.RemoveAt(guest.Behind.Count - 1);
                (guest.LoadingPos, guest.LoadingDate) = (pos, date);
                guest.Loading = Task.Run(() =>
                {
                    var loaded = _world.Create(pos);
                    return (loaded.ModifiedUtcMs, ChunkMessage(loaded));
                });
                return;
            }
            if (sent > 0 && spent + Stopwatch.GetElapsedTime(started).TotalMilliseconds > SyncBudgetMs) return;
            guest.Behind.RemoveAt(guest.Behind.Count - 1);
            // Une date dans le futur (horloge déréglée ce jour-là) ferait refuser le chunk à chaque fois.
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (chunk.ModifiedUtcMs > now && !Protocol.PlausibleDate(chunk.ModifiedUtcMs))
            {
                chunk.ModifiedUtcMs = now;
                _world.Replace(chunk);
            }
            guest.Link.Send(ChunkMessage(chunk));
            guest.Has[pos] = _dates[pos] = chunk.ModifiedUtcMs;
            count++;
            sent++;
        }
    }

    private static byte[] ChunkMessage(Chunk chunk)
    {
        var data = ChunkCodec.Encode(chunk);
        return Protocol.Build(Msg.Chunk, w => w.Write(data));
    }

    public override void LocalMove(double x, double y, double z, float yaw)
    {
        (_self.X, _self.Y, _self.Z, _self.Yaw) = (x, y, z, yaw);
        Broadcast(MoveMessage(0, x, y, z, yaw, Held, Mounting));
    }

    /// <summary>Raconte à ceux qui sont près les coups qui ont porté : à envoyer avant la liste des animaux.</summary>
    public void ShareBlows(IReadOnlyList<Blow> blows)
    {
        foreach (var blow in blows)
        foreach (var guest in _guests)
        {
            if (guest.Player is not { } player) continue;
            var far = Wildlife.SeenFrom(blow.Species);
            if (blow.By != player.Id && (Math.Abs(blow.X - player.X) >= far || Math.Abs(blow.Z - player.Z) >= far)) continue;
            guest.Link.Send(Protocol.Build(Msg.Struck, w =>
            {
                w.Write(blow.Id);
                w.Write((byte)blow.Species);
                foreach (var value in (ReadOnlySpan<float>)[blow.X, blow.Y, blow.Z, blow.Yaw, blow.Dx, blow.Dz]) w.Write(value);
                w.Write(blow.Died);
                w.Write(blow.Young);
                w.Write(blow.By);
            }));
        }
    }

    /// <summary>Le jeu de l'hôte fait partir le tir d'un invité.</summary>
    public Action<Veilleur, int, System.Numerics.Vector3, float, int>? Fire;

    public override void SetStance(byte stance) => Broadcast(StanceMessage(0, stance));

    public override void Swing() => Broadcast(SwingMessage(0));
    public override void Strike(int targetId, int held) => Judge(_self, targetId, held);

    private static byte[] SwingMessage(int id) => Protocol.Build(Msg.Swing, w => w.Write(id));

    private readonly Dictionary<int, double> _blows = [];

    /// <summary>Un joueur dit en avoir touché un autre : on le croit, sauf rythme ou distance impossibles.</summary>
    private void Judge(Veilleur from, int targetId, int held)
    {
        if (targetId == from.Id) return;
        var now = _clock.Elapsed.TotalSeconds;
        if (_blows.TryGetValue(from.Id, out var last) && now - last < Arms.CooldownOf(held) * 0.7) return;
        var guest = _guests.FirstOrDefault(g => g.Player?.Id == targetId);
        var target = targetId == _self.Id ? _self : guest?.Player;
        if (target is null || !Pvp.Plausible(held, target.X - from.X, target.Y - from.Y, target.Z - from.Z)) return;
        _blows[from.Id] = now;
        Wound(new(targetId, from.Id, held, 0, from.X, from.Z));
    }

    /// <summary>Prévient la victime, chez elle : au contact, ou par un tir que l'hôte a vu toucher.</summary>
    public void Wound(PlayerHit hit)
    {
        if (hit.Target == _self.Id) OnStruck(hit.By, hit.Weapon, hit.Halves, hit.FromX, hit.FromZ);
        else
            _guests.FirstOrDefault(g => g.Player?.Id == hit.Target)?.Link.Send(Protocol.Build(Msg.Hit, w =>
            {
                w.Write(hit.By);
                w.Write(hit.Weapon);
                w.Write(hit.Halves);
                w.Write(hit.FromX);
                w.Write(hit.FromZ);
            }));
    }

    /// <summary>Ce qu'un tir a rapporté à un invité : objets, butin et message.</summary>
    public void Reward(int playerId, Interaction result)
    {
        if (_guests.FirstOrDefault(g => g.Player?.Id == playerId) is not { } guest) return;
        if (result.Count > 0) guest.Link.Send(GiveMessage(result.Item, result.Count));
        GiveLoot(guest, result);
        if (result.Message is { } text) guest.Link.Send(Protocol.Build(Msg.Say, w => w.Write(text)));
    }

    /// <summary>Le butin tombe là où la créature est tombée (en créatif, il va dans le sac comme avant).</summary>
    private void GiveLoot(Guest guest, Interaction result)
    {
        if (result.Loot is not { } loot) return;
        if (Drops is not null && !Creative && result.At is { } at) Drops.Loot(at, loot);
        else
            foreach (var (item, count) in loot) guest.Link.Send(GiveMessage(item, count));
    }

    private bool _shotsShown;

    /// <summary>Envoie à chacun les projectiles proches ; une dernière liste vide quand il n'y en a plus.</summary>
    public void ShareShots(IReadOnlyList<Shot> shots)
    {
        if (shots.Count == 0 && !_shotsShown) return;
        _shotsShown = shots.Count > 0;
        foreach (var guest in _guests)
        {
            if (guest.Player is not { } player) continue;
            var near = shots.Where(s => Math.Abs(s.X - player.X) < 96 && Math.Abs(s.Z - player.Z) < 96).ToList();
            guest.Link.Send(Protocol.Build(Msg.Shots, w =>
            {
                w.Write(near.Count);
                foreach (var s in near)
                {
                    w.Write(s.Id);
                    w.Write(s.Weapon);
                    w.Write(s.Owner);
                    foreach (var value in (ReadOnlySpan<float>)[(float)s.X, (float)s.Y, (float)s.Z, s.VX, s.VY, s.VZ]) w.Write(value);
                    w.Write(s.Stuck);
                }
            }));
        }
    }

    private static byte[] StanceMessage(int id, byte stance) => Protocol.Build(Msg.Stance, w => { w.Write(id); w.Write(stance); });

    protected override void SendWorn(int worn)
    {
        _self.Worn = worn;
        Broadcast(WornMessage(0, worn));
    }

    private static byte[] WornMessage(int id, int worn) => Protocol.Build(Msg.Wear, w => { w.Write(id); w.Write(worn); });

    /// <summary>Envoie à chacun les animaux qui l'entourent.</summary>
    public void ShareCreatures(IReadOnlyList<Creature> creatures)
    {
        foreach (var guest in _guests)
        {
            if (guest.Player is not { } player) continue;
            // Les géants du ciel se voient de loin ; s'il y en a trop, les plus proches d'abord.
            var near = creatures
                .Where(c => Wildlife.SeenFrom(c.Species) is var far &&
                    Math.Abs(c.X - player.X) < far && Math.Abs(c.Z - player.Z) < far)
                .OrderBy(c => Math.Abs(c.X - player.X) + Math.Abs(c.Z - player.Z)).Take(128).ToList();
            guest.Link.Send(Protocol.Build(Msg.Creatures, w =>
            {
                w.Write(near.Count);
                foreach (var c in near)
                {
                    w.Write(c.Id);
                    w.Write((byte)c.Species);
                    w.Write((float)c.X);
                    w.Write((float)c.Y);
                    w.Write((float)c.Z);
                    w.Write(c.Yaw);
                    w.Write((byte)c.Anim);
                    w.Write(c.Young);
                    if (Wildlife.IsBossRank(c.Species)) w.Write((byte)Math.Round(c.Vigor * 255));
                    if (Creatures.IsLegend(c.Species))
                    {
                        w.Write((byte)Math.Round(c.Wake * 255));
                        w.Write((byte)c.Legend);
                    }
                }
            }));
        }
    }

    public override void Say(string text)
    {
        if (Chat.Clean(text) is { } clean) Relay(new ChatLine(_self.Id, _self.Name, clean));
    }

    public override void ShareWaypoint(Waypoint point) => Broadcast(WaypointMessage(_self.Name, point));

    private static byte[] WaypointMessage(string from, Waypoint point) => Protocol.Build(Msg.Waypoint, w =>
    {
        w.Write(from);
        WaypointBook.Write(w, point);
    });

    public override void ReportFaint() => Faint(_self);

    private void Faint(Veilleur who) => Relay(ChatLine.System($"{who.Name} a perdu connaissance."));

    /// <summary>Envoie une ligne à tous les invités et l'affiche chez l'hôte.</summary>
    private void Relay(ChatLine line)
    {
        Broadcast(ChatMessage(line));
        OnChat(line);
    }

    private static byte[] ChatMessage(ChatLine line) => Protocol.Build(Msg.Chat, w =>
    {
        w.Write(line.From);
        w.Write(line.Name);
        w.Write(line.Text);
    });

    private void Broadcast(byte[] message, Guest? except = null)
    {
        foreach (var guest in _guests)
            if (guest != except && guest.Player is not null)
                guest.Link.Send(message);
    }

    /// <param name="gone">Parti pour de bon (au revoir, expulsion) : inutile de le chercher.</param>
    private void Drop(Guest guest, bool gone = false, bool keepLink = false)
    {
        if (guest.Gone) return;
        guest.Gone = true;
        if (!keepLink) guest.Link.Dispose();
        _guests.Remove(guest);
        if (guest.Player is not { } player) return;
        if (!gone) Expect(guest.Key, new DateTimeOffset(guest.Heard).ToUnixTimeMilliseconds());
        Others.Remove(player.Id);
        Carts?.Leave(player.Id);
        Broadcast(Protocol.Build(Msg.Left, w => w.Write(player.Id)));
        Relay(ChatLine.System($"{player.Name} a quitté le rêve."));
        CountSleepers();
    }

    public override void Dispose()
    {
        Farewell();
        _listener.Stop();
        foreach (var guest in _guests) guest.Link.Dispose();
        foreach (var source in _sources) source.Dispose();
        _sources.Clear();
        _guests.Clear();
        Others.Clear();
    }
}
