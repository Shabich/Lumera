using System.Diagnostics;
using System.Net.Sockets;

namespace Lumera.Core.Net;

public sealed record Welcome(
    long Seed, double X, double Y, double Z, double Time, string WorldId, string HostName, List<Member> Members, int Relief = 1,
    WorldOptions? Options = null, double? Sail = null);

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

    public void Attach(World world)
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
        for (var i = 0; i < 200 && (Welcome is null || _world is not null); i++)
        {
            // Beaucoup de chunks d'un coup : le reste attend l'image suivante, dans le même ordre.
            if (i > 0 && Stopwatch.GetElapsedTime(started).TotalMilliseconds > MessageBudgetMs) break;
            if (!_link.TryReceive(out var message)) break;
            _heard = DateTime.UtcNow;
            try { Handle(message); }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException or IOException or System.Text.Json.JsonException)
            {
                End("Données invalides reçues de l'hôte.");
            }
            if (Ended is not null) return;
        }
        // Un hôte en veille ne ferme rien : sans nouvelles, on le dit au lieu de rester dans un monde figé.
        var silent = _world is not null && DateTime.UtcNow - _heard > Protocol.Silence;
        if (silent || _link.Closed && (Welcome is null || _world is not null)) End("La liaison avec l'hôte est coupée.");
    }

    private void Handle(byte[] message)
    {
        using var r = new BinaryReader(new MemoryStream(message));
        var type = (Msg)r.ReadByte();
        if (type == Msg.Refuse) { End(r.ReadString()); return; }
        if (type == Msg.Challenge && Welcome is null) { Hello(r.ReadExact(64)); return; }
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
            if (!Identity.Verify(hostKey, Protocol.Proof("hote", _nonce), r.ReadExact(200)))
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
                int item = r.ReadInt32(), amount = r.ReadInt32(), used = r.ReadInt32(), charm = r.ReadInt32();
                if (!Items.IsKnown(item) || amount is <= 0 or > 64 || !Enchants.IsValid(item, charm) ||
                    !Durability.IsValid(item, used, charm))
                    throw new InvalidDataException("Objet invalide.");
                OnReceived(item, amount, used, charm);
                break;
            case Msg.Chest:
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
                _world.ReceiveChest(at, content, date);
                OnChest(at);
                break;
            case Msg.Farm:
                Farm?.Merge(r.ReadFarm());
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
                    if (!Enum.IsDefined((Species)species) || species == (int)Species.Veilleur || anim > (int)Anim.Riposte ||
                        !float.IsFinite(cx + cy + cz + cyaw))
                        throw new InvalidDataException("Créature invalide.");
                    wild.Add(new Creature { Id = cid, Species = (Species)species, X = cx, Y = cy, Z = cz, Yaw = cyaw, Anim = (Anim)anim, Young = young });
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

    /// <summary>Les projectiles racontés par l'hôte.</summary>
    public IReadOnlyList<Shot> Shots { get; private set; } = [];

    public void Shoot(int weapon, System.Numerics.Vector3 aim, float charge, int enchant) =>
        _link.Send(Protocol.Build(Msg.Shoot, w => { w.Write(weapon); w.Write(aim.X); w.Write(aim.Y); w.Write(aim.Z); w.Write(charge); w.Write(enchant); }));

    public override void SetStance(byte stance) =>
        _link.Send(Protocol.Build(Msg.Stance, w => { w.Write(_id); w.Write(stance); }));

    protected override void SendWorn(int worn) =>
        _link.Send(Protocol.Build(Msg.Wear, w => { w.Write(_id); w.Write(worn); }));

    /// <summary>Les coups racontés par l'hôte, à montrer (le jeu vide la liste).</summary>
    public readonly List<Blow> Blows = [];

    /// <summary>Notre numéro dans la partie.</summary>
    public int Me => _id;

    /// <summary>L'hôte a refusé notre geste sur ce bloc : ce qu'on y a gagné ou dépensé est à annuler.</summary>
    public event Action<BlockPos>? Refused;

    public override void LocalEdit(BlockPos p, Block block) =>
        _link.Send(Protocol.Build(Msg.Edit, w => { w.Write(p); w.Write((ushort)block); }));

    public override void Say(string text)
    {
        if (Chat.Clean(text) is { } clean) _link.Send(Protocol.Build(Msg.Chat, w => w.Write(clean)));
    }

    public override void ShareWaypoint(Waypoint point) =>
        _link.Send(Protocol.Build(Msg.Waypoint, w => WaypointBook.Write(w, point)));

    public override void ReportFaint() => _link.Send(Protocol.Build(Msg.Fainted));

    public void Interact(int creatureId, int held) =>
        _link.Send(Protocol.Build(Msg.Interact, w => { w.Write(creatureId); w.Write(held); }));

    /// <summary>Partage notre élevage avec l'hôte ; il renvoie le mélange des deux.</summary>
    public void SendFarm()
    {
        if (Farm is { } farm) _link.Send(Protocol.Build(Msg.Farm, w => w.WriteFarm(farm.All)));
    }

    public void WriteSign(BlockPos p, string text) =>
        _link.Send(Protocol.Build(Msg.Sign, w => { w.Write(p); w.Write(text); }));

    public void Tend(BlockPos p) => _link.Send(Protocol.Build(Msg.Tend, w => w.Write(p)));

    public void OpenChest(BlockPos p) => _link.Send(Protocol.Build(Msg.Open, w => w.Write(p)));

    public void Deposit(BlockPos p, int item, int count, int wear = 0, int enchant = 0) =>
        _link.Send(Protocol.Build(Msg.Deposit, w => { w.Write(p); w.Write(item); w.Write(count); w.Write(wear); w.Write(enchant); }));

    public void Take(BlockPos p, int slot) =>
        _link.Send(Protocol.Build(Msg.Take, w => { w.Write(p); w.Write(slot); }));

    public override void LocalMove(double x, double y, double z, float yaw) =>
        _link.Send(MoveMessage(_id, x, y, z, yaw, Held, Mounting));

    private void End(string reason)
    {
        Ended ??= reason;
        _link.Dispose();
    }

    public override void Dispose() => _link.Dispose();
}
