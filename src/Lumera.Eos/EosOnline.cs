#if LUMERA_EOS
#nullable enable
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using Epic.OnlineServices.Lobby;
using Epic.OnlineServices.P2P;
using Epic.OnlineServices.Platform;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Eos;

/// <summary>
/// Epic Online Services : connexion anonyme par « Device ID » (pas de compte Epic), un salon par joueur,
/// paquets directs entre joueurs avec le relais d'Epic en secours. Tout se passe sur le fil qui appelle
/// <see cref="Tick"/>.
/// </summary>
internal sealed class EosOnline : IOnline
{
    private const string Bucket = "lumera", SocketName = "lumera";
    private const uint LobbySize = 16;
    private const ulong OutgoingLimit = 256 * 1024;

    // Le SDK ne s'initialise qu'une fois par programme.
    private static bool _initialized;

    private readonly PlatformInterface _platform;
    private readonly ConnectInterface _connect;
    private readonly LobbyInterface _lobbies;
    private readonly P2PInterface _p2p;
    private readonly string _playerName;
    private ProductUserId? _me;
    private SocketId _socket = new() { SocketName = SocketName };
    private string? _mine, _joined, _joinedOwner;
    private HashSet<string> _keys = [];
    private readonly Dictionary<string, (ProductUserId Peer, DateTime Since)> _requests = [];
    private readonly List<ulong> _notifications = [];
    private bool _disposed;

    public EosOnline(EosKeys keys, string playerName, IEnumerable<string> libraryFolders)
    {
        _playerName = Protocol.CleanName(playerName);
        EosLibrary.Use(libraryFolders);
        if (!_initialized)
        {
            var init = new InitializeOptions { ProductName = "Lumera", ProductVersion = GameInfo.Version };
            var result = PlatformInterface.Initialize(ref init);
            if (result is not (Result.Success or Result.AlreadyConfigured))
                throw new InvalidOperationException($"Internet indisponible : Epic ne démarre pas ({result}).");
            _initialized = true;
        }
        var options = new Options
        {
            ProductId = keys.ProductId,
            SandboxId = keys.SandboxId,
            DeploymentId = keys.DeploymentId,
            ClientCredentials = new ClientCredentials { ClientId = keys.ClientId, ClientSecret = keys.ClientSecret },
            Flags = PlatformFlags.DisableOverlay,
        };
        _platform = PlatformInterface.Create(ref options)
            ?? throw new InvalidOperationException("Internet indisponible : les valeurs de config/epic.json sont refusées.");
        _connect = _platform.GetConnectInterface();
        _lobbies = _platform.GetLobbyInterface();
        _p2p = _platform.GetP2PInterface();
        CreateDevice();
    }

    public bool Ready => _me is not null;
    public string Status { get; private set; } = "Connexion à Internet…";
    public string UserId => _me?.ToString() ?? "";
    public int MaxPacket => P2PInterface.MAX_PACKET_SIZE;
    public event Action<string>? PeerLost;
    public Func<string, bool>? Accepts { get; set; }

    /// <summary>Le nom du résultat d'Epic : il ne contient aucune valeur secrète.</summary>
    private void Fail(string step, Result result) =>
        Status = $"Internet indisponible : {step} a échoué ({result}).";

    private void CreateDevice()
    {
        // Le modèle d'appareil est volontairement vague : jamais le nom de l'ordinateur.
        var options = new CreateDeviceIdOptions { DeviceModel = "PC Lumera" };
        _connect.CreateDeviceId(ref options, null, (ref CreateDeviceIdCallbackInfo info) =>
        {
            if (info.ResultCode is Result.Success or Result.DuplicateNotAllowed) Login();
            else Fail("l'identification de l'appareil", info.ResultCode);
        });
    }

    private void Login()
    {
        var options = new LoginOptions
        {
            Credentials = new Credentials { Type = ExternalCredentialType.DeviceidAccessToken, Token = null },
            UserLoginInfo = new UserLoginInfo { DisplayName = _playerName },
        };
        _connect.Login(ref options, null, (ref Epic.OnlineServices.Connect.LoginCallbackInfo info) =>
        {
            if (info.ResultCode == Result.Success) Entered(info.LocalUserId);
            else if (info.ResultCode == Result.InvalidUser) CreateUser(info.ContinuanceToken);
            else Fail("la connexion", info.ResultCode);
        });
    }

    private void CreateUser(ContinuanceToken token)
    {
        var options = new CreateUserOptions { ContinuanceToken = token };
        _connect.CreateUser(ref options, null, (ref CreateUserCallbackInfo info) =>
        {
            if (info.ResultCode == Result.Success) Entered(info.LocalUserId);
            else Fail("la création du joueur", info.ResultCode);
        });
    }

    private void Entered(ProductUserId user)
    {
        var first = _me is null;
        _me = user;
        Status = "Connecté à Internet.";
        if (!first) return;

        // La session expire au bout d'une heure : on la renouvelle quand Epic prévient.
        var expiry = new AddNotifyAuthExpirationOptions();
        _connect.AddNotifyAuthExpiration(ref expiry, null, (ref AuthExpirationCallbackInfo _) => Login());

        var relay = new SetRelayControlOptions { RelayControl = RelayControl.AllowRelays };
        _p2p.SetRelayControl(ref relay);
        var queues = new SetPacketQueueSizeOptions
        {
            IncomingPacketQueueMaxSizeBytes = 16 * 1024 * 1024,
            OutgoingPacketQueueMaxSizeBytes = 4 * 1024 * 1024,
        };
        _p2p.SetPacketQueueSize(ref queues);

        var requests = new AddNotifyPeerConnectionRequestOptions { LocalUserId = _me, SocketId = _socket };
        _p2p.AddNotifyPeerConnectionRequest(ref requests, null, (ref OnIncomingConnectionRequestInfo info) =>
        {
            // Accepté seulement s'il est dans le salon ; il peut y apparaître un instant après.
            if (_requests.Count < 32) _requests[info.RemoteUserId.ToString()] = (info.RemoteUserId, DateTime.UtcNow);
        });
        var closed = new AddNotifyPeerConnectionClosedOptions { LocalUserId = _me, SocketId = _socket };
        _p2p.AddNotifyPeerConnectionClosed(ref closed, null, (ref OnRemoteConnectionClosedInfo info) =>
            PeerLost?.Invoke(info.RemoteUserId.ToString()));
        var members = new AddNotifyLobbyMemberStatusReceivedOptions();
        _lobbies.AddNotifyLobbyMemberStatusReceived(ref members, null, (ref LobbyMemberStatusReceivedCallbackInfo info) =>
        {
            if (info.CurrentStatus == LobbyMemberStatus.Joined || info.CurrentStatus == LobbyMemberStatus.Promoted) return;
            var lobby = info.LobbyId.ToString();
            if (info.TargetUserId.ToString() == UserId || info.CurrentStatus == LobbyMemberStatus.Closed)
            {
                if (lobby == _mine) _mine = null;
                if (lobby == _joined)
                {
                    // Mis dehors, ou partie fermée.
                    _joined = null;
                    if (_joinedOwner is { } owner) PeerLost?.Invoke(owner);
                }
            }
            else PeerLost?.Invoke(info.TargetUserId.ToString());
        });
    }

    public void Tick()
    {
        if (_disposed) return;
        _platform.Tick();
        if (_me is null || _requests.Count == 0) return;
        foreach (var (id, request) in _requests.ToArray())
        {
            if (IsMember(id) && Accepts?.Invoke(id) == true)
            {
                var accept = new AcceptConnectionOptions { LocalUserId = _me, RemoteUserId = request.Peer, SocketId = _socket };
                _p2p.AcceptConnection(ref accept);
                _requests.Remove(id);
            }
            else if (DateTime.UtcNow - request.Since > TimeSpan.FromSeconds(15)) _requests.Remove(id);
        }
    }

    public async Task<bool> Publish(IReadOnlyDictionary<string, string> card)
    {
        if (_me is null) return false;
        if (_mine is null)
        {
            var created = new TaskCompletionSource<bool>();
            var create = new CreateLobbyOptions
            {
                LocalUserId = _me,
                MaxLobbyMembers = LobbySize,
                PermissionLevel = LobbyPermissionLevel.Publicadvertised,
                BucketId = Bucket,
                DisableHostMigration = true,
                EnableJoinById = true,
            };
            _lobbies.CreateLobby(ref create, null, (ref CreateLobbyCallbackInfo info) =>
            {
                if (info.ResultCode == Result.Success) (_mine, _keys) = (info.LobbyId.ToString(), []);
                else Fail("la création du salon", info.ResultCode);
                created.SetResult(info.ResultCode == Result.Success);
            });
            if (!await created.Task) return false;
        }

        var start = new UpdateLobbyModificationOptions { LocalUserId = _me, LobbyId = _mine };
        var result = _lobbies.UpdateLobbyModification(ref start, out var change);
        if (result != Result.Success)
        {
            _mine = null;
            Fail("la mise à jour du salon", result);
            return false;
        }
        foreach (var (key, value) in card)
        {
            var add = new LobbyModificationAddAttributeOptions
            {
                Attribute = new AttributeData { Key = key, Value = new AttributeDataValue { AsUtf8 = value } },
                Visibility = LobbyAttributeVisibility.Public,
            };
            result = change.AddAttribute(ref add);
            if (result != Result.Success) Fail("la fiche du salon", result);
        }
        foreach (var key in _keys.Where(k => !card.ContainsKey(k)))
        {
            var remove = new LobbyModificationRemoveAttributeOptions { Key = key };
            change.RemoveAttribute(ref remove);
        }
        var updated = new TaskCompletionSource<bool>();
        var update = new UpdateLobbyOptions { LobbyModificationHandle = change };
        _lobbies.UpdateLobby(ref update, null, (ref UpdateLobbyCallbackInfo info) =>
        {
            var done = info.ResultCode is Result.Success or Result.NoChange;
            if (done)
            {
                _keys = [.. card.Keys];
                Status = "Connecté à Internet.";
            }
            else
            {
                if (info.ResultCode == Result.NotFound) _mine = null;
                Fail("la mise à jour du salon", info.ResultCode);
            }
            updated.SetResult(done);
        });
        var ok = await updated.Task;
        change.Release();
        return ok;
    }

    public Task<IReadOnlyList<OnlineLobby>?> Find(IReadOnlyList<string> codes) => Search("CODE", codes);

    public Task<IReadOnlyList<OnlineLobby>?> FindTag(string tag) => Search("TAG", [tag]);

    public Task<IReadOnlyList<OnlineLobby>?> FindRequests(string code) => Search("REQ" + code, ["1"]);

    private async Task<IReadOnlyList<OnlineLobby>?> Search(string key, IReadOnlyList<string> values)
    {
        if (_me is null || values.Count == 0) return null;
        var create = new CreateLobbySearchOptions { MaxResults = 50 };
        var result = _lobbies.CreateLobbySearch(ref create, out var search);
        if (result != Result.Success)
        {
            Fail("la recherche d'amis", result);
            return null;
        }
        try
        {
            var parameter = new LobbySearchSetParameterOptions
            {
                Parameter = new AttributeData { Key = key, Value = new AttributeDataValue { AsUtf8 = string.Join(';', values) } },
                ComparisonOp = values.Count == 1 ? ComparisonOp.Equal : ComparisonOp.Anyof,
            };
            result = search.SetParameter(ref parameter);
            if (result != Result.Success)
            {
                Fail("la recherche d'amis", result);
                return null;
            }
            var done = new TaskCompletionSource<Result>();
            var find = new LobbySearchFindOptions { LocalUserId = _me };
            search.Find(ref find, null, (ref LobbySearchFindCallbackInfo info) => done.SetResult(info.ResultCode));
            result = await done.Task;
            if (result == Result.NotFound) return [];
            if (result != Result.Success)
            {
                Fail("la recherche d'amis", result);
                return null;
            }
            var found = new List<OnlineLobby>();
            var count = new LobbySearchGetSearchResultCountOptions();
            for (uint i = 0, n = search.GetSearchResultCount(ref count); i < n; i++)
            {
                var copy = new LobbySearchCopySearchResultByIndexOptions { LobbyIndex = i };
                if (search.CopySearchResultByIndex(ref copy, out var details) != Result.Success) continue;
                if (Read(details) is { } lobby) found.Add(lobby);
                details.Release();
            }
            return found;
        }
        finally { search.Release(); }
    }

    private static OnlineLobby? Read(LobbyDetails details)
    {
        var infoOptions = new LobbyDetailsCopyInfoOptions();
        if (details.CopyInfo(ref infoOptions, out var info) != Result.Success || info is not { } lobby) return null;
        var card = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var count = new LobbyDetailsGetAttributeCountOptions();
        for (uint i = 0, n = details.GetAttributeCount(ref count); i < n; i++)
        {
            var copy = new LobbyDetailsCopyAttributeByIndexOptions { AttrIndex = i };
            if (details.CopyAttributeByIndex(ref copy, out var attribute) == Result.Success &&
                attribute is { Data: { } data } && data.Value.ValueType == AttributeType.String)
                card[data.Key.ToString().ToUpperInvariant()] = data.Value.AsUtf8.ToString();
        }
        return new OnlineLobby(lobby.LobbyId.ToString(), lobby.LobbyOwnerUserId.ToString(), card);
    }

    public async Task<string?> Join(OnlineLobby lobby, IReadOnlyDictionary<string, string> badge)
    {
        if (_me is null) return "Pas encore connecté à Internet.";
        Leave();
        // Attendre d'être sorti : sinon, en revenant aussitôt, la sortie défaisait la nouvelle entrée.
        await _leaving;
        var done = new TaskCompletionSource<Result>();
        var join = new JoinLobbyByIdOptions { LocalUserId = _me, LobbyId = lobby.Id };
        _lobbies.JoinLobbyById(ref join, null, (ref JoinLobbyByIdCallbackInfo info) => done.SetResult(info.ResultCode));
        var result = await done.Task;
        if (result is not (Result.Success or Result.LobbyLobbyAlreadyExists))
            return result is Result.NotFound ? "La partie de ton ami est fermée." : $"Impossible de rejoindre ({result}).";
        (_joined, _joinedOwner) = (lobby.Id, lobby.Owner);
        return await ShowBadge(lobby.Id, badge) ? null : "Impossible de se présenter à ton ami.";
    }

    /// <summary>Pose notre insigne sur notre place dans un salon.</summary>
    internal async Task<bool> ShowBadge(string lobby, IReadOnlyDictionary<string, string> badge)
    {
        var start = new UpdateLobbyModificationOptions { LocalUserId = _me, LobbyId = lobby };
        if (_lobbies.UpdateLobbyModification(ref start, out var change) != Result.Success) return false;
        foreach (var (key, value) in badge)
        {
            var add = new LobbyModificationAddMemberAttributeOptions
            {
                Attribute = new AttributeData { Key = key, Value = new AttributeDataValue { AsUtf8 = value } },
                Visibility = LobbyAttributeVisibility.Public,
            };
            change.AddMemberAttribute(ref add);
        }
        var updated = new TaskCompletionSource<bool>();
        var update = new UpdateLobbyOptions { LobbyModificationHandle = change };
        _lobbies.UpdateLobby(ref update, null, (ref UpdateLobbyCallbackInfo info) =>
            updated.SetResult(info.ResultCode is Result.Success or Result.NoChange));
        var ok = await updated.Task;
        change.Release();
        return ok;
    }

    public IReadOnlyList<string> Guests => [.. Members(_mine).Where(id => id != UserId)];

    public IReadOnlyDictionary<string, string> MemberBadge(string peer)
    {
        var badge = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var mine = Details(_mine);
        if (mine.Handle is not { } details) return badge;
        var target = ProductUserId.FromString(peer);
        var count = new LobbyDetailsGetMemberAttributeCountOptions { TargetUserId = target };
        for (uint i = 0, n = details.GetMemberAttributeCount(ref count); i < n; i++)
        {
            var copy = new LobbyDetailsCopyMemberAttributeByIndexOptions { TargetUserId = target, AttrIndex = i };
            if (details.CopyMemberAttributeByIndex(ref copy, out var attribute) == Result.Success &&
                attribute is { Data: { } data } && data.Value.ValueType == AttributeType.String)
                badge[data.Key.ToString().ToUpperInvariant()] = data.Value.AsUtf8.ToString();
        }
        return badge;
    }

    public void Kick(string peer)
    {
        if (_me is null || _mine is null) return;
        var kick = new KickMemberOptions { LocalUserId = _me, LobbyId = _mine, TargetUserId = ProductUserId.FromString(peer) };
        _lobbies.KickMember(ref kick, null, (ref KickMemberCallbackInfo _) => { });
    }

    private Task _leaving = Task.CompletedTask;

    public void Leave()
    {
        if (_me is null || _joined is null) return;
        var leave = new LeaveLobbyOptions { LocalUserId = _me, LobbyId = _joined };
        _joined = null;
        var left = new TaskCompletionSource<bool>();
        _leaving = left.Task;
        _lobbies.LeaveLobby(ref leave, null, (ref LeaveLobbyCallbackInfo _) => left.TrySetResult(true));
    }

    public bool IsMember(string peer) => Members(_mine).Contains(peer) || Members(_joined).Contains(peer);

    /// <summary>La copie locale d'un salon, rendue au SDK à la fin du bloc.</summary>
    private readonly struct LobbyCopy(LobbyDetails? handle) : IDisposable
    {
        public LobbyDetails? Handle => handle;
        public void Dispose() => handle?.Release();
    }

    private LobbyCopy Details(string? lobby)
    {
        if (_me is null || lobby is null) return default;
        var copy = new CopyLobbyDetailsHandleOptions { LobbyId = lobby, LocalUserId = _me };
        return new LobbyCopy(_lobbies.CopyLobbyDetailsHandle(ref copy, out var details) == Result.Success ? details : null);
    }

    private List<string> Members(string? lobby)
    {
        var found = new List<string>();
        using var copy = Details(lobby);
        if (copy.Handle is not { } details) return found;
        var count = new LobbyDetailsGetMemberCountOptions();
        for (uint i = 0, n = details.GetMemberCount(ref count); i < n; i++)
        {
            var at = new LobbyDetailsGetMemberByIndexOptions { MemberIndex = i };
            if (details.GetMemberByIndex(ref at)?.ToString() is { } id) found.Add(id);
        }
        return found;
    }

    /// <summary>Efface l'identification de cet appareil (le prochain lancement en créera une autre).</summary>
    internal async Task<bool> ForgetDevice()
    {
        var done = new TaskCompletionSource<bool>();
        var options = new DeleteDeviceIdOptions();
        _connect.DeleteDeviceId(ref options, null, (ref DeleteDeviceIdCallbackInfo info) =>
            done.SetResult(info.ResultCode is Result.Success or Result.NotFound));
        return await done.Task;
    }

    /// <summary>
    /// À la toute fin du programme : sans cela le SDK plante en se fermant. Ensuite il ne peut plus redémarrer.
    /// </summary>
    internal static void ShutdownSdk()
    {
        if (!_initialized) return;
        _initialized = false;
        PlatformInterface.Shutdown();
    }

    /// <summary>Pour l'essai à la main (tools/EosTry) : notre propre salon.</summary>
    internal string? OwnLobby => _mine;

    public bool Send(string peer, byte[] packet)
    {
        if (_me is null) return false;
        var queue = new GetPacketQueueInfoOptions();
        if (_p2p.GetPacketQueueInfo(ref queue, out var info) == Result.Success &&
            info.OutgoingPacketQueueCurrentSizeBytes > OutgoingLimit) return false;
        var send = new SendPacketOptions
        {
            LocalUserId = _me,
            RemoteUserId = ProductUserId.FromString(peer),
            SocketId = _socket,
            Data = new ArraySegment<byte>(packet),
            Reliability = PacketReliability.ReliableOrdered,
            AllowDelayedDelivery = true,
        };
        return _p2p.SendPacket(ref send) == Result.Success;
    }

    private ProductUserId? _sender;

    public bool TryReceive(out string peer, out byte[] packet)
    {
        (peer, packet) = ("", []);
        if (_me is null) return false;
        var next = new GetNextReceivedPacketSizeOptions { LocalUserId = _me };
        if (_p2p.GetNextReceivedPacketSize(ref next, out var size) != Result.Success) return false;
        var data = new byte[size];
        var receive = new ReceivePacketOptions { LocalUserId = _me, MaxDataSizeBytes = size };
        var socket = new SocketId();
        if (_p2p.ReceivePacket(ref receive, ref _sender!, ref socket, out _, new ArraySegment<byte>(data), out var written) != Result.Success)
            return false;
        peer = socket.SocketName == SocketName ? _sender!.ToString() : "";
        packet = written == size ? data : data[..(int)written];
        return true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        Leave();
        // On ferme notre salon pour ne pas rester « en ligne » ; une seconde au plus.
        if (_me is not null && _mine is not null)
        {
            var closed = false;
            var destroy = new DestroyLobbyOptions { LocalUserId = _me, LobbyId = _mine };
            _lobbies.DestroyLobby(ref destroy, null, (ref DestroyLobbyCallbackInfo _) => closed = true);
            for (var i = 0; i < 100 && !closed; i++)
            {
                _platform.Tick();
                Thread.Sleep(10);
            }
        }
        _disposed = true;
        // Plus aucun appel au SDK ensuite (la partie peut encore fermer ses liaisons).
        _me = null;
        _platform.Release();
    }
}
#endif
