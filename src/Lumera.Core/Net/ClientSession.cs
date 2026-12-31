using System.Diagnostics;
using System.Net.Sockets;

namespace Lumera.Core.Net;

public sealed record Welcome(
    long Seed, double X, double Y, double Z, double Time, string WorldId, string HostName, List<Member> Members, int Relief = 1,
    WorldOptions? Options = null, double? Sail = null);

/// <summary>Comment on a perdu l'hôte : pas du tout (refus, erreur), coupure, ou au revoir.</summary>
public enum Loss { None, Cut, Goodbye }

/// <summary>Côté invité. Le monde n'existe qu'après le message de bienvenue (il faut la graine).</summary>
public sealed class ClientSession : Session
{
    private readonly ILink _link;
    private int _id;
    private World? _world;
    private bool _backedUp;

    public Welcome? Welcome { get; private set; }
    /// <summary>Raison de la fin de la partie, ou null tant qu'elle continue.</summary>
    public string? Ended { get; private set; }
    /// <summary>Dernière heure du jour annoncée par l'hôte.</summary>
    public double? HostTime { get; set; }

    public Loss Loss { get; private set; }
    /// <summary>Une partie nous a répondu au bout de la liaison.</summary>
    internal bool Answered { get; private set; }
    /// <summary>La dernière liste de relève reçue.</summary>
    public Succession? Plan { get; private set; }
    /// <summary>L'hôte nous envoie chez cette autre partie, et depuis quand nous étions séparés.</summary>
    public Peer? Redirect { get; private set; }
    public long? SplitSince { get; private set; }
    public event Action<Succession, IReadOnlyList<Member>>? PlanReceived;
    /// <summary>L'identité qu'on doit trouver au bout (relève) ; null : n'importe quel hôte qui prouve la sienne.</summary>
    internal string? Expected { get; set; }
    /// <summary>Date du dernier message de l'hôte.</summary>
    public long HeardUtcMs => new DateTimeOffset(_heard).ToUnixTimeMilliseconds();

    /// <summary>Rangements et prises pas encore confirmés par l'hôte.</summary>
    private readonly Queue<(BlockPos At, Stack Stack)> _storing = new();

    /// <summary>Ce qu'on a sorti d'un coffre (l'hôte le confirme) : le coffre et les objets.</summary>
    public event Action<BlockPos, Stack>? Withdrawn;

    /// <summary>Dit à l'hôte où nous joindre si nous prenons sa suite.</summary>
    public void Announce(int port, string onlineId) =>
        _link.Send(Protocol.Build(Msg.Reach, w => { w.Write(port); w.Write(onlineId); }));

    private readonly Identity _identity;
    private readonly byte[] _nonce = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
    private string _code = "", _name = "";
    private int _look;

    private ClientSession(ILink link, Identity identity) => (_link, _identity) = (link, identity);

    /// <summary>Le code ne sert que la première fois : ensuite l'identité suffit.</summary>
    public static async Task<ClientSession> ConnectAsync(
        string host, int port, string code, string name, Identity? identity = null, int look = 0)
    {
        var client = new TcpClient();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await client.ConnectAsync(host, port, timeout.Token).ConfigureAwait(false);
        }
        catch
        {
            client.Dispose();
            throw;
        }
        return Over(new Connection(client, Protocol.MaxMessage), code, name, identity, look);
    }

    /// <summary>La même partie, sur une liaison déjà ouverte (Internet).</summary>
    public static ClientSession Over(ILink link, string code, string name, Identity? identity = null, int look = 0) =>
        new(link, identity ?? Identity.Create()) { _code = code.Trim(), _name = Protocol.CleanName(name), _look = look };

    /// <summary>Se présente en signant le nombre envoyé par l'hôte.</summary>
    private void Hello(byte[] challenge) => _link.Send(Protocol.Build(Msg.Hello, w =>
    {
        w.Write(GameInfo.Version);
        w.Write(_code);
        w.Write(_name);
        w.Write(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        w.Write(_identity.PublicKey);
        w.WriteBytes(_identity.Sign(Protocol.Proof("invite", challenge)));
        w.WriteBytes(_nonce);
        w.Write(_look);
    }));

    public override bool Connected => Ended is null;

    /// <param name="splitSince">Après une coupure : depuis quand l'autre partie a pu changer ces chunks.</param>
    public void Attach(World world, long? splitSince = null)
    {
        if (Welcome is null || world.Seed != Welcome.Seed || world.Generator.Relief != Welcome.Relief ||
            world.Generator.Chosen != Welcome.Options)
        {
            End("Ta copie de ce monde n'a pas la même graine : impossible de les fusionner.");
            return;
        }
        _world = world;
        // Tout de suite à l'heure de navigation de l'hôte : à son bord, le pont est bien sous nos pieds.
        if (Welcome.Sail is { } sail) world.SailTime = sail;
        var index = world.ModifiedIndex().ToList();
        var sent = 0;
        do
        {
            var batch = index.Skip(sent).Take(Protocol.ManifestBatch).ToList();
            sent += batch.Count;
            _link.Send(Protocol.Build(Msg.Manifest, w =>
            {
                w.Write(batch.Count);
                foreach (var (pos, date) in batch) { w.Write(pos.X); w.Write(pos.Z); w.Write(date); }
                w.Write(sent >= index.Count);
                if (splitSince is { } since) w.Write(since);
            }));
        } while (sent < index.Count);
    }

    private DateTime _heard = DateTime.UtcNow;
    private const double MessageBudgetMs = 3;

    public override void Poll(double timeOfDay)
    {
        if (Ended is not null) return;
        // Tant que le monde n'est pas créé, on s'arrête après la bienvenue : la suite attend dans la file.
        var started = Stopwatch.GetTimestamp();
        var drained = false;
        for (var i = 0; i < 200 && (Welcome is null || _world is not null); i++)
        {
            // Beaucoup de chunks d'un coup : le reste attend l'image suivante, dans le même ordre.
            if (i > 0 && Stopwatch.GetElapsedTime(started).TotalMilliseconds > MessageBudgetMs) break;
            if (!_link.TryReceive(out var message))
            {
                drained = true;
                break;
            }
            _heard = DateTime.UtcNow;
            try { Handle(message); }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException or IOException or System.Text.Json.JsonException)
            {
                End("Données invalides reçues de l'hôte.");
            }
            if (Ended is not null) return;
        }
        // Un hôte en veille ne ferme rien : sans nouvelles, on le dit au lieu de rester dans un monde figé.
        var patience = Plan is { Next.Count: > 0 } ? Protocol.HostSilence : Protocol.Silence;
        var silent = _world is not null && DateTime.UtcNow - _heard > patience;
        // Coupée : on lit d'abord tout ce qui est arrivé (l'au revoir est en dernier).
        if (silent || _link.Closed && (Welcome is null || drained && _world is not null))
            End("La liaison avec l'hôte est coupée.", _world is null ? Loss.None : Loss.Cut);
    }

    private void Handle(byte[] message)
    {
        using var r = new BinaryReader(new MemoryStream(message));
        var type = (Msg)r.ReadByte();
        if (type == Msg.Refuse) { End(r.ReadString()); return; }
        if (type == Msg.Challenge && Welcome is null)
        {
            Answered = true;
            Hello(r.ReadExact(64));
            return;
        }
        if (type == Msg.Welcome)
        {
            _id = r.ReadInt32();
            var seed = r.ReadInt64();
            int relief = r.ReadByte();
            var rules = r.ReadString() is { Length: > 0 and < 2000 } json
                ? System.Text.Json.JsonSerializer.Deserialize<WorldOptions>(json)?.Checked() : null;
            double x = r.ReadDouble(), y = r.ReadDouble(), z = r.ReadDouble(), time = r.ReadDouble();
            // L'identifiant sert de nom de dossier : il doit avoir exactement la forme attendue.
            var worldId = Guid.TryParseExact(r.ReadString(), "N", out var id) ? id.ToString("N") : "";
            var hostName = Protocol.CleanName(r.ReadString());
            var hostKey = r.ReadString();
            if (!Identity.Verify(hostKey, Protocol.Proof("hote", _nonce), r.ReadExact(200)) ||
                Expected is not null && hostKey != Expected)
            {
                End("L'hôte n'a pas pu prouver son identité.");
                return;
            }
            var members = r.ReadMembers();
            double? sail = r.BaseStream.Position < r.BaseStream.Length &&
                r.ReadDouble() is var sailed && double.IsFinite(sailed) ? sailed : null;
            Welcome = new Welcome(seed, x, y, z, time, worldId, hostName, members, relief, rules, sail);
            return;
        }
        if (_world is null) return;

        switch (type)
        {
            case Msg.Block:
                var p = r.ReadPos();
                var block = r.ReadBlock();
                if (_world.ApplyRemote(p, block, r.ReadInt64())) OnBlock(p);
                break;
            case Msg.Flow:
                var wet = r.ReadPos();
                var liquid = r.ReadBlock();
                if (_world.ApplyRemote(wet, liquid, r.ReadInt64())) OnFlow(wet);
                break;
            case Msg.Sign:
                var board = r.ReadPos();
                var written = r.ReadString();
                if (_world.SetSign(board, written, r.ReadInt64())) OnBlock(board);
                break;
            case Msg.Undone:
                Refused?.Invoke(r.ReadPos());
                break;
            case Msg.Chunk:
                var chunk = ChunkCodec.Decode(r.ReadBytes(message.Length - 1));
                if (!Protocol.PlausibleDate(chunk.ModifiedUtcMs)) throw new InvalidDataException("Date invalide.");
                // Copie de secours avant que la fusion ne remplace quelque chose qu'on avait construit.
                if (!_backedUp && _world.IsKept(chunk.Pos))
                {
                    _world.Backup();
                    _backedUp = true;
                }
                _world.Replace(chunk);
                OnChunk(chunk.Pos);
                break;
            case Msg.Want:
                var count = r.ReadInt32();
                if (count is < 0 or > 16) throw new InvalidDataException("Demande invalide.");
                for (var i = 0; i < count; i++)
                {
                    var pos = new ChunkPos(r.ReadInt32(), r.ReadInt32());
                    if (!pos.InRange) throw new InvalidDataException("Chunk hors du monde.");
                    var mine = _world.GetOrCreate(pos);
                    if (!mine.IsModified) continue;
                    var data = ChunkCodec.Encode(mine);
                    _link.Send(Protocol.Build(Msg.Upload, w => w.Write(data)));
                    OnShared(pos);
                }
                break;
            case Msg.Common:
                var common = r.ReadInt32();
                if (common is < 0 or > Protocol.ManifestBatch) throw new InvalidDataException("Liste invalide.");
                for (var i = 0; i < common; i++) OnShared(new ChunkPos(r.ReadInt32(), r.ReadInt32()));
                break;
            case Msg.Give:
                var given = ReadStack(r);
                // Sorti d'un coffre : son nouveau contenu arrive dans le même message, rien ne peut s'intercaler.
                if (r.BaseStream.Position < r.BaseStream.Length)
                {
                    var emptied = ReadChest(r);
                    OnReceived(given.Item, given.Count, given.Wear, given.Enchant);
                    Withdrawn?.Invoke(emptied, given);
                }
                else OnReceived(given.Item, given.Count, given.Wear, given.Enchant);
                break;
            case Msg.Lie:
                var sleeper = r.ReadInt32();
                var bed = r.ReadBed();
                if (sleeper == _id) SelfBed = bed;
                else if (Others.TryGetValue(sleeper, out var lying)) lying.Bed = bed;
                break;
            case Msg.Drops:
                Drops = r.ReadDrops();
                break;
            case Msg.Grabbed:
                var got = r.ReadStack();
                Grabbed?.Invoke(got, r.ReadOrigin());
                break;
            case Msg.Mined:
                var dug = r.ReadPos();
                var ore = r.ReadBlock();
                Mined?.Invoke(dug, ore, r.ReadInt32());
                break;
            case Msg.Ping:
                var question = r.ReadInt32();
                _link.Send(Protocol.Build(Msg.Pong, w => w.Write(question)));
                break;
            case Msg.Stored:
                if (!_storing.TryDequeue(out var stored)) throw new InvalidDataException("Rangement inattendu.");
                var back = r.ReadBoolean() ? ReadStack(r) : null;
                if (r.BaseStream.Position < r.BaseStream.Length) ReadChest(r);
                if (back is null) break;
                OnReceived(back.Item, back.Count, back.Wear, back.Enchant);
                Withdrawn?.Invoke(stored.At, back);
                break;
            case Msg.Chest:
                ReadChest(r);
                break;
            case Msg.Plan:
                var plan = Succession.Read(r);
                var roll = r.ReadMembers();
                // L'hôte est là où nous l'avons trouvé.
                if (_link is Connection direct)
                    plan = plan with { Host = plan.Host with { Address = direct.RemoteAddress } };
                Plan = plan;
                PlanReceived?.Invoke(plan, roll);
                break;
            case Msg.Goodbye:
                var last = Succession.Read(r);
                if (r.ReadBoolean())
                {
                    Redirect = Peer.Read(r);
                    var since = r.ReadInt64();
                    if (since > 0) SplitSince = since;
                }
                if (_link is Connection known) last = last with { Host = last.Host with { Address = known.RemoteAddress } };
                Plan = last;
                End("L'hôte a quitté la partie.", Loss.Goodbye);
                break;
            case Msg.Overruled:
                var overruled = r.ReadInt32();
                if (overruled is < 0 or > Protocol.ManifestBatch) throw new InvalidDataException("Liste invalide.");
                for (var i = 0; i < overruled; i++) OnOverruled(new ChunkPos(r.ReadInt32(), r.ReadInt32()));
                break;
            case Msg.Farm:
                Farm?.Merge(r.ReadFarm());
                break;
            case Msg.Legends:
                Legends?.Merge(r.ReadLegends());
                break;
            case Msg.Say:
                var said = r.ReadString();
                if (said.Length <= 200) OnNotice(said);
                break;
            case Msg.Chat:
                int from = r.ReadInt32();
                var name = r.ReadString();
                if (Chat.Clean(r.ReadString()) is { } line)
                    OnChat(from < 0 ? ChatLine.System(line) : new ChatLine(from, Protocol.CleanName(name), line));
                break;
            case Msg.Waypoint:
                var sender = Protocol.CleanName(r.ReadString());
                OnWaypoint(sender, WaypointBook.Read(r));
                break;
            case Msg.Joined:
                var joined = new Veilleur { Id = r.ReadInt32(), Name = Protocol.CleanName(r.ReadString()), Look = r.ReadInt32() };
                (joined.X, joined.Y, joined.Z) = (r.ReadDouble(), r.ReadDouble(), r.ReadDouble());
                if (joined.Id != _id && Others.Count < Protocol.MaxPlayers) Others[joined.Id] = joined;
                break;
            case Msg.Left:
                Others.Remove(r.ReadInt32());
                break;
            case Msg.Carts:
                var carts = r.ReadCarts();
                Carts?.Reset(carts);
                break;
            case Msg.Move:
                if (Others.TryGetValue(r.ReadInt32(), out var v))
                    (v.X, v.Y, v.Z, v.Yaw, v.Held, v.Mounting) =
                        (r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadSingle(), r.ReadInt32(), Mounting.Read(r));
                break;
            case Msg.Creatures:
                var wildCount = r.ReadInt32();
                if (wildCount is < 0 or > 128) throw new InvalidDataException("Trop de créatures.");
                var wild = new List<Creature>(wildCount);
                for (var i = 0; i < wildCount; i++)
                {
                    int cid = r.ReadInt32(), species = r.ReadByte();
                    float cx = r.ReadSingle(), cy = r.ReadSingle(), cz = r.ReadSingle(), cyaw = r.ReadSingle();
                    int anim = r.ReadByte();
                    var young = r.ReadBoolean();
                    if (!Enum.IsDefined((Species)species) || species == (int)Species.Veilleur || anim > (int)Anim.Travail ||
                        !float.IsFinite(cx + cy + cz + cyaw))
                        throw new InvalidDataException("Créature invalide.");
                    var vigor = Wildlife.IsBossRank((Species)species) ? r.ReadByte() / 255f : 1;
                    var (wake, legend) = (0f, LegendState.Intact);
                    if (Creatures.IsLegend((Species)species))
                    {
                        wake = r.ReadByte() / 255f;
                        legend = (LegendState)Math.Min(r.ReadByte(), (byte)LegendState.Captured);
                    }
                    wild.Add(new Creature { Id = cid, Species = (Species)species, X = cx, Y = cy, Z = cz, Yaw = cyaw, Anim = (Anim)anim, Young = young, Vigor = vigor, Wake = wake, Legend = legend });
                }
                Wild = wild;
                break;
            case Msg.Struck:
                var hitId = r.ReadInt32();
                var kind = (Species)r.ReadByte();
                float hx = r.ReadSingle(), hy = r.ReadSingle(), hz = r.ReadSingle(), hyaw = r.ReadSingle(), pushX = r.ReadSingle(), pushZ = r.ReadSingle();
                bool died = r.ReadBoolean(), small = r.ReadBoolean();
                var by = r.ReadInt32();
                if (!Enum.IsDefined(kind) || !float.IsFinite(hx + hy + hz + hyaw + pushX + pushZ))
                    throw new InvalidDataException("Coup invalide.");
                if (Blows.Count < 64) Blows.Add(new(hitId, kind, hx, hy, hz, hyaw, pushX, pushZ, died, small, by));
                // Morte : on ne la vise plus, sans attendre la prochaine liste.
                if (died) Wild = Wild.Where(c => c.Id != hitId).ToList();
                break;
            case Msg.Shots:
                var shotCount = r.ReadInt32();
                if (shotCount is < 0 or > Wildlife.MaxShots) throw new InvalidDataException("Trop de projectiles.");
                var flying = new List<Shot>(shotCount);
                for (var i = 0; i < shotCount; i++)
                {
                    int sid = r.ReadInt32(), launched = r.ReadInt32(), owner = r.ReadInt32();
                    float sx = r.ReadSingle(), sy = r.ReadSingle(), sz = r.ReadSingle(), vx = r.ReadSingle(), vy = r.ReadSingle(), vz = r.ReadSingle();
                    var stuck = r.ReadBoolean();
                    if (Arms.Of(launched) is null || !float.IsFinite(sx + sy + sz + vx + vy + vz))
                        throw new InvalidDataException("Projectile invalide.");
                    flying.Add(new Shot { Id = sid, Weapon = launched, Owner = owner, X = sx, Y = sy, Z = sz, VX = vx, VY = vy, VZ = vz, Stuck = stuck });
                }
                Shots = flying;
                break;
            case Msg.Hit:
                int hitter = r.ReadInt32(), blade = r.ReadInt32(), halves = r.ReadInt32();
                double fromX = r.ReadDouble(), fromZ = r.ReadDouble();
                if (double.IsFinite(fromX + fromZ) && halves is >= 0 and <= 100) OnStruck(hitter, blade, halves, fromX, fromZ);
                break;
            case Msg.Swing:
                OnSwung(r.ReadInt32());
                break;
            case Msg.Stance:
                var who = r.ReadInt32();
                var pose = r.ReadByte();
                if (Others.TryGetValue(who, out var posed) && pose <= 2) posed.Stance = pose;
                break;
            case Msg.Wear:
                var wearer = r.ReadInt32();
                var worn = r.ReadInt32();
                if (Others.TryGetValue(wearer, out var dressed)) dressed.Worn = Worn.From(worn).Code;
                break;
            case Msg.Time:
                var time = r.ReadDouble();
                if (double.IsFinite(time)) HostTime = Math.Abs(time % 1);
                var rain = r.ReadSingle();
                if (float.IsFinite(rain)) Rain = Math.Clamp(rain, 0, 1);
                // Les navires suivent l'heure de navigation de l'hôte ; un petit écart ne les fait pas sauter.
                if (_world is not null && r.BaseStream.Position < r.BaseStream.Length &&
                    r.ReadDouble() is var sail && double.IsFinite(sail) && Math.Abs(sail - _world.SailTime) > 0.3)
                    _world.SailTime = sail;
                break;
        }
    }

    private static Stack ReadStack(BinaryReader r)
    {
        int item = r.ReadInt32(), amount = r.ReadInt32(), used = r.ReadInt32(), charm = r.ReadInt32();
        return Items.IsKnown(item) && amount is > 0 and <= 64 && Enchants.IsValid(item, charm) &&
            Durability.IsValid(item, used, charm)
            ? new Stack(item, amount, used, charm) : throw new InvalidDataException("Objet invalide.");
    }

    private BlockPos ReadChest(BinaryReader r)
    {
        var at = r.ReadPos();
        var date = r.ReadInt64();
        var content = new Stack?[Lumera.Core.Chunk.ChestSlots];
        for (var i = 0; i < content.Length; i++)
        {
            int id = r.ReadInt32(), n = r.ReadInt32(), wear = r.ReadInt32(), enchant = r.ReadInt32();
            if (n == 0) continue;
            if (!Items.IsKnown(id) || n < 0 || n > Items.Get(id).MaxStack ||
                !Enchants.IsValid(id, enchant) || !Durability.IsValid(id, wear, enchant))
                throw new InvalidDataException("Coffre invalide.");
            content[i] = new Stack(id, n, wear, enchant);
        }
        _world!.ReceiveChest(at, content, date);
        OnChest(at);
        return at;
    }

    /// <summary>Les projectiles racontés par l'hôte.</summary>
    public IReadOnlyList<Shot> Shots { get; private set; } = [];

    public void Shoot(int weapon, System.Numerics.Vector3 aim, float charge, int enchant) =>
        _link.Send(Protocol.Build(Msg.Shoot, w => { w.Write(weapon); w.Write(aim.X); w.Write(aim.Y); w.Write(aim.Z); w.Write(charge); w.Write(enchant); }));

    public override void SetStance(byte stance) =>
        _link.Send(Protocol.Build(Msg.Stance, w => { w.Write(_id); w.Write(stance); }));

    private void CartAct(byte action, Action<BinaryWriter>? write = null) =>
        _link.Send(Protocol.Build(Msg.CartAct, w => { w.Write(action); write?.Invoke(w); }));

    public override void PlaceCart(BlockPos rail, float yaw) => CartAct(0, w => { w.Write(rail); w.Write(yaw); });
    public override void TakeCart(int id) => CartAct(1, w => w.Write(id));
    public override void BoardCart(int id) => CartAct(2, w => w.Write(id));
    public override void LeaveCart() => CartAct(3);
    public override void PushCart(float push) => CartAct(4, w => w.Write(push));

    /// <summary>Notre numéro dans la partie.</summary>
    public int Me => _id;

    protected override void SendWorn(int worn) =>
        _link.Send(Protocol.Build(Msg.Wear, w => { w.Write(_id); w.Write(worn); }));

    /// <summary>Les coups racontés par l'hôte, à montrer (le jeu vide la liste).</summary>
    public readonly List<Blow> Blows = [];

    /// <summary>L'hôte a refusé notre geste sur ce bloc : ce qu'on y a gagné ou dépensé est à annuler.</summary>
    public event Action<BlockPos>? Refused;

    public override void Lie(BlockPos? bed)
    {
        if (bed == SelfBed) return;
        SelfBed = bed;
        _link.Send(Protocol.Build(Msg.Lie, w => w.WriteBed(bed)));
    }

    /// <summary>Mort : l'hôte pose notre sac par terre, à l'endroit où il nous sait.</summary>
    public void Spill(IReadOnlyList<Stack> stacks) => _link.Send(Protocol.Build(Msg.Spill, w =>
    {
        w.Write(stacks.Count);
        foreach (var stack in stacks) w.Write(stack);
    }));

    public override void LocalEdit(BlockPos p, Block block) => SendEdit(p, block, -1, false);

    /// <summary>On a cassé ce bloc : c'est l'hôte qui fera tomber ce qu'il donne.</summary>
    public void Harvest(BlockPos p, int held, bool lucky) => SendEdit(p, Block.Air, held, lucky);

    private void SendEdit(BlockPos p, Block block, int held, bool lucky) =>
        _link.Send(Protocol.Build(Msg.Edit, w => { w.Write(p); w.Write((ushort)block); w.Write(held); w.Write(lucky); }));

    /// <summary>Les objets par terre, tels que l'hôte les raconte.</summary>
    public IReadOnlyList<Drop> Drops { get; private set; } = [];
    /// <summary>L'hôte nous donne ce qu'on a ramassé (et le chunk du bloc qui l'avait donné).</summary>
    public event Action<Stack, ChunkPos?>? Grabbed;

    /// <summary>L'hôte confirme qu'on a cassé ce bloc, avec cet outil.</summary>
    public event Action<BlockPos, Block, int>? Mined;

    public void Grab(int drop, int room) => _link.Send(Protocol.Build(Msg.Grab, w => { w.Write(drop); w.Write(room); }));

    /// <summary>
    /// L'hôte nous a parlé à l'instant. Sinon on ne jette rien : l'objet se perdrait dans une liaison morte.
    /// </summary>
    public bool CanThrow => Ended is null && !_link.Closed && DateTime.UtcNow - _heard < TimeSpan.FromSeconds(3);

    public void Throw(Stack stack, System.Numerics.Vector3 aim) =>
        _link.Send(Protocol.Build(Msg.Throw, w => { w.Write(stack); w.Write(aim.X); w.Write(aim.Y); w.Write(aim.Z); }));

    /// <summary>
    /// Les objets au sol reviennent-ils à ce joueur ? Seulement au premier successeur, après un vrai au revoir :
    /// autrement, deux joueurs pourraient les recréer chacun chez soi.
    /// </summary>
    public bool HandsDropsTo(string key) => Loss == Loss.Goodbye && Redirect is null && Plan?.Next.FirstOrDefault()?.Key == key;

    public override void Say(string text)
    {
        if (Chat.Clean(text) is { } clean) _link.Send(Protocol.Build(Msg.Chat, w => w.Write(clean)));
    }

    public override void ShareWaypoint(Waypoint point) =>
        _link.Send(Protocol.Build(Msg.Waypoint, w => WaypointBook.Write(w, point)));

    public override void Strike(int targetId, int held) =>
        _link.Send(Protocol.Build(Msg.Hit, w => { w.Write(targetId); w.Write(held); }));
    public override void Swing() => _link.Send(Protocol.Build(Msg.Swing, w => w.Write(_id)));

    public override void ReportFaint() => _link.Send(Protocol.Build(Msg.Fainted));

    public void Interact(int creatureId, int held) =>
        _link.Send(Protocol.Build(Msg.Interact, w => { w.Write(creatureId); w.Write(held); }));

    /// <summary>Partage notre élevage avec l'hôte ; il renvoie le mélange des deux.</summary>
    public void SendFarm()
    {
        if (Farm is { } farm) _link.Send(Protocol.Build(Msg.Farm, w => w.WriteFarm(farm.All)));
        if (Legends is { } legends) _link.Send(Protocol.Build(Msg.Legends, w => w.WriteLegends(legends.All)));
    }

    public void WriteSign(BlockPos p, string text) =>
        _link.Send(Protocol.Build(Msg.Sign, w => { w.Write(p); w.Write(text); }));

    public void Tend(BlockPos p) => _link.Send(Protocol.Build(Msg.Tend, w => w.Write(p)));

    public void OpenChest(BlockPos p) => _link.Send(Protocol.Build(Msg.Open, w => w.Write(p)));

    public void Deposit(BlockPos p, int item, int count, int wear = 0, int enchant = 0)
    {
        // Gardé jusqu'à la réponse : si l'hôte disparaît avant, les objets reviennent au sac.
        _storing.Enqueue((p, new Stack(item, count, wear, enchant)));
        _link.Send(Protocol.Build(Msg.Deposit, w => { w.Write(p); w.Write(item); w.Write(count); w.Write(wear); w.Write(enchant); }));
    }

    public void Take(BlockPos p, int slot) =>
        _link.Send(Protocol.Build(Msg.Take, w => { w.Write(p); w.Write(slot); }));

    public override void LocalMove(double x, double y, double z, float yaw) =>
        _link.Send(MoveMessage(_id, x, y, z, yaw, Held, Mounting));

    private void End(string reason, Loss loss = Loss.None)
    {
        if (Ended is not null) return;
        Ended = reason;
        Loss = loss;
        _link.Dispose();
        // Les bêtes et les tirs de l'hôte disparaissent avec lui.
        (Wild, Shots) = ([], []);
        // L'hôte n'a pas confirmé : les objets reviennent, et notre coffre (sans eux) devient le plus récent.
        var pending = _storing.ToArray();
        _storing.Clear();
        foreach (var (at, stack) in pending)
        {
            _world?.Touch(at.Chunk);
            OnReceived(stack.Item, stack.Count, stack.Wear, stack.Enchant);
            Withdrawn?.Invoke(at, stack);
        }
    }

    public override void Dispose()
    {
        // Un vrai départ : l'hôte n'aura pas à nous chercher.
        if (Ended is null && Welcome is not null && !_link.Closed)
        {
            _link.Send(Protocol.Build(Msg.Bye));
            _link.CloseAfterSending();
            if (_link is Connection)
            {
                // Le programme va peut-être se fermer : on laisse à l'au revoir le temps de partir.
                var until = DateTime.UtcNow + TimeSpan.FromMilliseconds(200);
                while (DateTime.UtcNow < until && _link.Waiting > 0) Thread.Sleep(2);
                Thread.Sleep(10);
                return;
            }
        }
        _link.Dispose();
    }

    /// <summary>Pour les essais : la liaison tombe sans prévenir.</summary>
    public void Abandon() => _link.Dispose();
}
