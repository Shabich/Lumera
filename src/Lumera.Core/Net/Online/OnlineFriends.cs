using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lumera.Core.Net;

/// <summary>Un ami d'Internet, tel qu'on le voit maintenant.</summary>
public sealed class OnlineFriend
{
    public required string Code { get; init; }
    public string Name { get; set; } = "";
    /// <summary>Son salon, s'il a lancé le jeu.</summary>
    public OnlineLobby? Lobby { get; set; }
    public bool Online => Lobby is not null;
    /// <summary>Sa partie est ouverte : on peut le rejoindre.</summary>
    public bool Playing { get; set; }
    /// <summary>Il est dans un monde (seul, hôte ou invité).</summary>
    public bool InGame { get; set; }
    public bool InvitesMe { get; set; }
    /// <summary>On a répondu « Ignorer » : on ne le redit pas tant que cette invitation dure.</summary>
    public bool Ignored { get; set; }
}

/// <summary>Quelqu'un qui demande à être notre ami.</summary>
public sealed record FriendRequest(string Code, string Name);

/// <summary>
/// Notre demande encore sans réponse. <see cref="Code"/> est vide tant qu'on n'a pas trouvé en ligne le joueur
/// de ce pseudo et de ce tag.
/// </summary>
public sealed record PendingFriend(string Code, string Name, string Tag);

/// <summary>Un joueur trouvé par son pseudo et son tag : rien n'est accordé tant qu'on ne l'a pas ajouté.</summary>
public sealed record FoundPlayer(string Code, string Name, string Tag);

/// <summary>
/// La liste d'amis, les demandes, les codes amis, qui est en ligne et les invitations : tout est à nous, le
/// service en ligne ne fait que porter les fiches. Le code ami est tiré de la clé publique du joueur (il le suit
/// donc d'un ordinateur à l'autre) et chaque fiche est signée : personne ne peut se faire passer pour un autre.
///
/// Une demande voyage sur la fiche de celui qui demande (« REQ » + le code visé), tant qu'elle attend. L'autre la
/// cherche, et répond sur sa propre fiche (« YES » ou « NO » + le code du demandeur) tant qu'il la voit : il
/// suffit que les deux soient en ligne en même temps, une fois. Un retrait se dit avec « BYE ».
/// </summary>
public sealed class OnlineFriends
{
    public const int Max = 32, CodeLength = 12, TagLength = 6;
    /// <summary>
    /// Bornes : demandes envoyées en attente, demandes reçues affichées, refus et retraits retenus. La fiche d'un
    /// salon n'a que 64 cases, d'où les petits nombres.
    /// </summary>
    public const int MaxPending = 8, MaxIncoming = 16, MaxRefused = 64, MaxAnswers = 8;
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    /// <summary>Le service limite le nombre de recherches et de mises à jour par minute.</summary>
    private const double RefreshSeconds = 12, SlowRefreshSeconds = 30, PublishSeconds = 3;
    private const int CodesPerSearch = 4;

    private sealed record Saved(string Code, string Name);
    /// <summary>Gardé à part de la liste d'amis : une ancienne version ne les prend pas pour des amis.</summary>
    private sealed record Waiting(List<PendingFriend>? Pending, List<string>? Refused, List<string>? Removed);

    private readonly IOnline _online;
    private readonly Identity _identity;
    private readonly string? _path;
    private readonly List<OnlineFriend> _friends = [];
    private readonly HashSet<string> _invited = [];
    private string _published = "";
    private readonly List<PendingFriend> _pending = [];
    private readonly List<FriendRequest> _incoming = [];
    private readonly List<string> _refused = [], _removed = [];
    /// <summary>À qui l'on répond oui ou non sur notre fiche, en ce moment.</summary>
    private readonly HashSet<string> _yes = [], _no = [], _announced = [];
    private double _sincePublish = PublishSeconds, _sinceRefresh = SlowRefreshSeconds;
    private Task<bool>? _publishing;
    private Task? _refreshing;
    private int _nextHandle;

    public OnlineFriends(IOnline online, Identity identity, string? path = null)
    {
        (_online, _identity, _path) = (online, identity, path);
        MyCode = CodeOf(identity.PublicKey);
        MyTag = TagOf(identity.PublicKey);
        if (path is null) return;
        if (File.Exists(path))
            try
            {
                foreach (var f in Read(path))
                    if (Normalize(f.Code) is { } code && code != MyCode && _friends.All(x => x.Code != code) && _friends.Count < Max)
                        _friends.Add(new OnlineFriend { Code = code, Name = Protocol.CleanName(f.Name ?? "") });
            }
            catch (JsonException) { File.Copy(path, path + ".abime", overwrite: true); }
        ReadWaiting();
    }

    private string WaitingPath => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_path!))!,
        Path.GetFileNameWithoutExtension(_path!) + "-demandes.json");

    private void ReadWaiting()
    {
        if (!File.Exists(WaitingPath)) return;
        Waiting? saved;
        try { saved = JsonSerializer.Deserialize<Waiting>(File.ReadAllText(WaitingPath)); }
        catch (JsonException) { return; }
        foreach (var p in saved?.Pending ?? [])
        {
            var code = Normalize(p.Code) ?? "";
            var tag = p.Tag ?? "";
            if (_pending.Count < MaxPending && code != MyCode && (code.Length > 0 || tag.Length == TagLength) && !IsKnown(code))
                _pending.Add(new PendingFriend(code, Protocol.CleanName(p.Name ?? ""), tag));
        }
        _refused.AddRange((saved?.Refused ?? []).Select(Normalize).OfType<string>().Take(MaxRefused));
        _removed.AddRange((saved?.Removed ?? []).Select(Normalize).OfType<string>().Take(MaxAnswers));
    }

    private bool IsKnown(string code) => code.Length > 0 && _friends.Any(f => f.Code == code);

    private static List<Saved> Read(string path) => JsonSerializer.Deserialize<List<Saved>>(File.ReadAllText(path)) ?? [];

    /// <summary>
    /// Écrit la liste, même vide : le joueur s'est montré une fois, on pourra recevoir ses demandes dès le
    /// prochain lancement.
    /// </summary>
    public void Remember()
    {
        if (_path is not null && !File.Exists(_path)) Save();
    }

    public string MyCode { get; }
    /// <summary>Les chiffres après le « # » : ils suivent l'identité, pas le pseudo.</summary>
    public string MyTag { get; }
    /// <summary>Ce qu'on donne à un ami pour qu'il nous trouve : « Alex#482913 ».</summary>
    public string MyHandle => $"{Protocol.CleanName(MyName)}#{MyTag}";
    public string MyName { get; set; } = "";
    /// <summary>Notre partie est ouverte.</summary>
    public bool Open { get; set; }
    /// <summary>Ce que la partie ouverte ajoute à la fiche (voir <see cref="Relay.Card"/>).</summary>
    public Func<Dictionary<string, string>>? Extra { get; set; }
    public IReadOnlyList<OnlineFriend> All => _friends;
    /// <summary>Augmente à chaque changement visible : l'écran sait qu'il faut se redessiner.</summary>
    public int Revision { get; private set; }
    /// <summary>Un ami vient de nous inviter.</summary>
    public event Action<OnlineFriend>? Invited;
    /// <summary>Quelqu'un demande à être notre ami.</summary>
    public event Action<FriendRequest>? Requested;
    /// <summary>Notre demande a été acceptée.</summary>
    public event Action<OnlineFriend>? Accepted;
    /// <summary>Notre demande a été refusée.</summary>
    public event Action<PendingFriend>? Refused;
    /// <summary>Nous sommes dans un monde.</summary>
    public bool InGame { get; set; }
    public IReadOnlyList<PendingFriend> Pending => _pending;
    public IReadOnlyList<FriendRequest> Incoming => _incoming;

    public static string CodeOf(string publicKey)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("lumera:ami:" + publicKey));
        return string.Create(CodeLength, hash, (chars, bytes) =>
        {
            for (var i = 0; i < chars.Length; i++) chars[i] = Alphabet[bytes[i] % Alphabet.Length];
        });
    }

    public static string TagOf(string publicKey)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("lumera:tag:" + publicKey));
        return (BitConverter.ToUInt64(hash) % 1_000_000).ToString("D6");
    }

    /// <summary>« Alex#482913 » en pseudo et tag ; null si la saisie n'a pas cette forme.</summary>
    public static (string Name, string Tag)? ParseHandle(string? text)
    {
        var mark = text?.LastIndexOf('#') ?? -1;
        if (mark < 0) return null;
        var typed = text![..mark].Trim();
        var tag = text[(mark + 1)..].Trim();
        var name = Protocol.CleanName(typed);
        return typed.Length > 0 && tag.Length == TagLength && tag.All(char.IsAsciiDigit) ? (name, tag) : null;
    }

    /// <summary>
    /// Cherche les joueurs en ligne portant ce pseudo et ce tag. Le tag annoncé par la fiche ne compte pas : on
    /// le recalcule depuis la clé prouvée. Null : la recherche a échoué.
    /// </summary>
    public async Task<IReadOnlyList<FoundPlayer>?> Lookup(string name, string tag)
    {
        // Pas de ConfigureAwait : le service en ligne s'utilise depuis le fil du jeu.
        if (!_online.Ready || await _online.FindTag(tag) is not { } lobbies) return null;
        var found = new Dictionary<string, FoundPlayer>();
        foreach (var lobby in lobbies)
        {
            if (!lobby.Card.TryGetValue("CODE", out var code) || code == MyCode || !Genuine(lobby, code)) continue;
            if (TagOf(ProvenKey(lobby.Card, lobby.Owner)!) != tag) continue;
            var theirs = Protocol.CleanName(lobby.Card.GetValueOrDefault("NAME") ?? "");
            if (string.Equals(theirs, name, StringComparison.OrdinalIgnoreCase))
                found[code] = new FoundPlayer(code, theirs, tag);
        }
        return [.. found.Values.OrderBy(p => p.Code)];
    }

    /// <summary>Le code saisi, sans tirets ni espaces ; null s'il ne ressemble pas à un code.</summary>
    public static string? Normalize(string? text)
    {
        var code = new string((text ?? "").ToUpperInvariant().Where(c => c is not ('-' or ' ')).ToArray());
        return code.Length == CodeLength && code.All(Alphabet.Contains) ? code : null;
    }

    public static string Pretty(string code) => $"{code[..4]}-{code[4..8]}-{code[8..]}";

    /// <summary>
    /// Enregistre un ami directement, sans demande (l'autre ne le sait pas). Le jeu passe par
    /// <see cref="Request"/> ; ceci sert aux essais et aux listes d'avant les demandes.
    /// </summary>
    public string? Add(string text)
    {
        if (Check(text, out var code) is { } problem) return problem;
        if (_friends.Count >= Max) return $"Liste pleine ({Max} amis).";
        Befriend(code, "");
        return null;
    }

    private string? Check(string text, out string code)
    {
        code = Normalize(text) ?? "";
        if (code.Length == 0) return "Ce code n'est pas valable (12 lettres et chiffres).";
        if (code == MyCode) return "C'est ton propre code.";
        return IsKnown(code) ? "Tu as déjà cet ami." : null;
    }

    /// <summary>
    /// Demande à ce joueur d'être notre ami (on est amis seulement s'il accepte). S'il nous l'avait déjà demandé,
    /// c'est accepté. Renvoie un message d'erreur, ou null.
    /// </summary>
    public string? Request(string text, string name = "")
    {
        if (Check(text, out var code) is { } problem) return problem;
        if (_incoming.Any(r => r.Code == code)) return Accept(code);
        if (_pending.Any(p => p.Code == code)) return "Ta demande attend déjà sa réponse.";
        name = name.Length > 0 ? Protocol.CleanName(name) : "";
        _refused.Remove(code);
        _removed.Remove(code);
        // La même personne, demandée plus tôt par son pseudo et pas encore trouvée.
        _pending.RemoveAll(p => p.Code.Length == 0 && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return Wait(new PendingFriend(code, name, ""));
    }

    /// <summary>Demande par pseudo et tag quand le joueur n'est pas en ligne : on le cherchera encore.</summary>
    public string? RequestLater(string name, string tag)
    {
        name = Protocol.CleanName(name);
        if (tag == MyTag && name.Equals(Protocol.CleanName(MyName), StringComparison.OrdinalIgnoreCase))
            return "C'est ton propre pseudo.";
        if (_pending.Any(p => p.Tag == tag && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return "Ta demande attend déjà sa réponse.";
        return Wait(new PendingFriend("", name, tag));
    }

    private string? Wait(PendingFriend pending)
    {
        if (_pending.Count >= MaxPending) return $"Déjà {MaxPending} demandes en attente : annules-en une.";
        _pending.Add(pending);
        Soon();
        Changed(save: true);
        return null;
    }

    /// <summary>Retire notre demande restée sans réponse.</summary>
    public void Cancel(PendingFriend pending)
    {
        if (_pending.Remove(pending)) Changed(save: true);
    }

    /// <summary>Accepte une demande reçue. Renvoie un message d'erreur, ou null.</summary>
    public string? Accept(string code)
    {
        if (_incoming.FirstOrDefault(r => r.Code == code) is not { } request) return "Cette demande n'est plus là.";
        if (_friends.Count >= Max) return $"Liste pleine ({Max} amis).";
        Befriend(code, request.Name);
        Answer(_yes, code);
        Soon();
        return null;
    }

    public void Refuse(string code)
    {
        if (_incoming.RemoveAll(r => r.Code == code) == 0) return;
        _refused.Remove(code);
        _refused.Add(code);
        if (_refused.Count > MaxRefused) _refused.RemoveAt(0);
        Answer(_no, code);
        Changed(save: true);
    }

    private static void Answer(HashSet<string> answers, string code)
    {
        if (answers.Count < MaxAnswers) answers.Add(code);
    }

    private OnlineFriend Befriend(string code, string name)
    {
        var friend = new OnlineFriend { Code = code, Name = name };
        _friends.Add(friend);
        _incoming.RemoveAll(r => r.Code == code);
        _pending.RemoveAll(p => p.Code == code);
        _refused.Remove(code);
        _removed.Remove(code);
        Soon();
        Changed(save: true);
        return friend;
    }

    /// <summary>Retire un ami, chez nous et (dès qu'on se croise en ligne) chez lui.</summary>
    public void Remove(string code)
    {
        _invited.Remove(code);
        _yes.Remove(code);
        if (_friends.RemoveAll(f => f.Code == code) == 0) return;
        _removed.Remove(code);
        _removed.Add(code);
        if (_removed.Count > MaxAnswers) _removed.RemoveAt(0);
        Changed(save: true);
    }

    /// <summary>Cette identité est-elle un de nos amis ? (Il entre alors chez nous sans code.)</summary>
    public bool IsFriend(string publicKey)
    {
        var code = CodeOf(publicKey);
        return _friends.Any(f => f.Code == code);
    }

    public bool IsInvited(string code) => _invited.Contains(code);

    public void Invite(string code)
    {
        if (_friends.Any(f => f.Code == code) && _invited.Add(code)) Changed(save: false);
    }

    /// <summary>« Ignorer » l'invitation de cet ami.</summary>
    public void Ignore(string code)
    {
        if (_friends.FirstOrDefault(f => f.Code == code) is not { InvitesMe: true, Ignored: false } friend) return;
        friend.Ignored = true;
        Changed(save: false);
    }

    /// <summary>La fiche affichée dans notre salon.</summary>
    public Dictionary<string, string> Card(string userId)
    {
        var card = new Dictionary<string, string>
        {
            ["CODE"] = MyCode,
            ["TAG"] = MyTag,
            ["NAME"] = Protocol.CleanName(MyName),
            ["VER"] = GameInfo.Version,
            ["OPEN"] = Open ? "1" : "0",
            ["PLAY"] = InGame || Open ? "1" : "0",
        };
        foreach (var pending in _pending.Where(p => p.Code.Length > 0)) card["REQ" + pending.Code] = "1";
        foreach (var code in _yes) card["YES" + code] = "1";
        foreach (var code in _no) card["NO" + code] = "1";
        foreach (var code in _removed) card["BYE" + code] = "1";
        foreach (var (key, value) in Badge(userId)) card[key] = value;
        if (Open) Split(card, "INV", string.Concat(_invited.Order()));
        if (Open && Extra is { } extra)
            foreach (var (key, value) in extra()) card[key] = value;
        return card;
    }

    /// <summary>
    /// Notre clé publique et une signature qui la lie à ce compte en ligne : recopiée par un autre, elle ne
    /// vaut rien.
    /// </summary>
    public Dictionary<string, string> Badge(string userId)
    {
        var badge = new Dictionary<string, string>();
        Split(badge, "K", _identity.PublicKey);
        Split(badge, "S", _signature.TryGetValue(userId, out var s) ? s : _signature[userId] = Convert.ToBase64String(_identity.Sign(Proof(userId))));
        return badge;
    }

    /// <summary>La clé publique prouvée par cet insigne pour ce compte, ou null.</summary>
    public static string? ProvenKey(IReadOnlyDictionary<string, string> badge, string userId)
    {
        var key = Join(badge, "K");
        if (key.Length is 0 or > 200) return null;
        try { return Identity.Verify(key, Proof(userId), Convert.FromBase64String(Join(badge, "S"))) ? key : null; }
        catch (FormatException) { return null; }
    }

    private readonly Dictionary<string, string> _signature = [];
    private static byte[] Proof(string userId) => Encoding.UTF8.GetBytes("lumera:presence:" + userId);

    /// <summary>Le service limite la longueur d'une valeur : on coupe en morceaux numérotés.</summary>
    private static void Split(Dictionary<string, string> card, string key, string value)
    {
        const int piece = 48;
        for (var i = 0; i * piece < value.Length; i++)
            card[key + i] = value.Substring(i * piece, Math.Min(piece, value.Length - i * piece));
    }

    private static string Join(IReadOnlyDictionary<string, string> card, string key)
    {
        var text = new StringBuilder();
        for (var i = 0; i < 16 && card.TryGetValue(key + i, out var part); i++) text.Append(part);
        return text.ToString();
    }

    /// <summary>La fiche est-elle bien celle du joueur de ce code, publiée par ce compte ?</summary>
    public static bool Genuine(OnlineLobby lobby, string code) =>
        lobby.Card.TryGetValue("CODE", out var claimed) && claimed == code &&
        ProvenKey(lobby.Card, lobby.Owner) is { } key && CodeOf(key) == code;

    /// <summary>Demande des nouvelles tout de suite (bouton « Actualiser »).</summary>
    public void Refresh() => _sinceRefresh = SlowRefreshSeconds;

    /// <summary>Des nouvelles dans quelques secondes : ni trop tard, ni assez souvent pour lasser le service.</summary>
    private void Soon() => _sinceRefresh = Math.Max(_sinceRefresh, Period - 4);

    private double Period => _friends.Count + _pending.Count <= 8 ? RefreshSeconds : SlowRefreshSeconds;

    /// <summary>À appeler à chaque image, après <see cref="IOnline.Tick"/>.</summary>
    public void Tick(double delta)
    {
        _sincePublish += delta;
        _sinceRefresh += delta;
        if (!Open && _invited.Count > 0) _invited.Clear();
        if (!_online.Ready) return;

        if (_publishing is { IsCompleted: true } published)
        {
            _publishing = null;
            if (!published.IsCompletedSuccessfully || !published.Result) _published = "";
        }
        if (_publishing is null && _sincePublish >= PublishSeconds)
        {
            var card = Card(_online.UserId);
            var text = string.Join('\n', card.OrderBy(a => a.Key).Select(a => $"{a.Key}={a.Value}"));
            if (text != _published)
            {
                (_published, _sincePublish) = (text, 0);
                _publishing = _online.Publish(card);
            }
        }

        if (_refreshing is { IsCompleted: true } done)
        {
            _ = done.Exception;
            _refreshing = null;
        }
        if (_refreshing is null && _sinceRefresh >= Period)
        {
            _sinceRefresh = 0;
            _refreshing = News();
        }
    }

    /// <summary>Un tour complet : nos amis et ceux qu'on a demandés, puis les demandes qu'on nous fait.</summary>
    private async Task News()
    {
        // Pas de ConfigureAwait : le service en ligne s'utilise depuis le fil du jeu.
        var codes = _friends.Select(f => f.Code).Concat(_pending.Select(p => p.Code).Where(c => c.Length > 0)).ToList();
        foreach (var batch in codes.Chunk(CodesPerSearch))
            if (await _online.Find(batch) is { } found) Update(batch, found);
        if (await _online.FindRequests(MyCode) is { } asking) Receive(asking);

        // Une seule recherche par pseudo à chaque tour, chacun son tour.
        var unknown = _pending.Where(p => p.Code.Length == 0).ToList();
        if (unknown.Count == 0) return;
        var sought = unknown[_nextHandle++ % unknown.Count];
        if (await Lookup(sought.Name, sought.Tag) is not [var player] || !_pending.Contains(sought)) return;
        _pending.Remove(sought);
        Request(player.Code, player.Name);
        Changed(save: true);
    }

    /// <summary>L'ami qui a ce monde ouvert en ce moment, s'il y en a un.</summary>
    public OnlineFriend? HostingWorld(string worldId)
    {
        if (worldId.Length == 0) return null;
        var tag = Claim.Tag(worldId).ToString();
        return _friends.FirstOrDefault(f => f is { Playing: true, Lobby: { } lobby } && lobby.Card.GetValueOrDefault("W") == tag);
    }

    /// <summary>La case de la fiche qui nous concerne est-elle cochée ?</summary>
    private bool Says(OnlineLobby lobby, string word) => lobby.Card.GetValueOrDefault(word + MyCode) == "1";

    private void Update(IReadOnlyList<string> codes, IReadOnlyList<OnlineLobby> found)
    {
        var changed = false;
        foreach (var code in codes)
        {
            var genuine = found.Where(l => Genuine(l, code)).ToList();
            // Un vieux salon peut traîner après un plantage : on préfère celui où la partie est ouverte.
            var lobby = genuine.OrderByDescending(l => l.Card.GetValueOrDefault("OPEN") == "1").FirstOrDefault();
            var name = lobby is not null && lobby.Card.TryGetValue("NAME", out var n) ? Protocol.CleanName(n) : null;

            if (_pending.FirstOrDefault(p => p.Code == code) is { } pending)
            {
                if (genuine.Any(l => Says(l, "YES")) && _friends.Count < Max)
                {
                    var accepted = Befriend(code, name ?? pending.Name);
                    Accepted?.Invoke(accepted);
                }
                else if (genuine.Any(l => Says(l, "NO")))
                {
                    _pending.Remove(pending);
                    Changed(save: true);
                    Refused?.Invoke(pending);
                }
                else if (name is not null && name != pending.Name)
                {
                    _pending[_pending.IndexOf(pending)] = pending with { Name = name };
                    Changed(save: true);
                }
            }

            if (_friends.FirstOrDefault(f => f.Code == code) is not { } friend) continue;
            // Il nous a retiré. Tous ses salons doivent le dire : un vieux salon oublié ne suffit pas.
            if (genuine.Count > 0 && genuine.All(l => Says(l, "BYE")))
            {
                _friends.Remove(friend);
                _invited.Remove(code);
                _yes.Remove(code);
                Changed(save: true);
                continue;
            }
            var playing = lobby?.Card.GetValueOrDefault("OPEN") == "1";
            var inGame = playing || lobby?.Card.GetValueOrDefault("PLAY") == "1";
            var invites = playing && Join(lobby!.Card, "INV").Chunk(CodeLength).Any(c => new string(c) == MyCode);
            name ??= friend.Name;
            var fresh = invites && !friend.InvitesMe;
            if (friend.Online != (lobby is not null) || friend.Playing != playing || friend.InGame != inGame ||
                friend.InvitesMe != invites || friend.Name != name)
                changed = true;
            var renamed = friend.Name != name;
            (friend.Lobby, friend.Playing, friend.InGame, friend.InvitesMe, friend.Name) = (lobby, playing, inGame, invites, name);
            if (!invites) friend.Ignored = false;
            if (renamed) Save();
            if (fresh) Invited?.Invoke(friend);
        }
        if (changed) Revision++;
    }

    /// <summary>
    /// Les demandes qu'on nous fait en ce moment. N'importe qui peut en envoyer : chaque fiche est vérifiée, et
    /// leur nombre est borné.
    /// </summary>
    private void Receive(IReadOnlyList<OnlineLobby> asking)
    {
        var seen = new Dictionary<string, string>();
        var yes = new HashSet<string>();
        var no = new HashSet<string>();
        foreach (var lobby in asking)
        {
            if (!Says(lobby, "REQ") || !lobby.Card.TryGetValue("CODE", out var code) || Normalize(code) != code ||
                code == MyCode || !Genuine(lobby, code)) continue;
            var name = Protocol.CleanName(lobby.Card.GetValueOrDefault("NAME") ?? "");
            if (_pending.Any(p => p.Code == code) && _friends.Count < Max)
            {
                // On se l'est demandé l'un à l'autre : c'est oui.
                Accepted?.Invoke(Befriend(code, name));
                Answer(yes, code);
            }
            else if (IsKnown(code)) Answer(yes, code);
            else if (_refused.Contains(code)) Answer(no, code);
            else seen[code] = name;
        }

        // Celles déjà affichées gardent leur place : un déluge de nouvelles ne les chasse pas.
        var next = _incoming.Where(r => seen.ContainsKey(r.Code)).Select(r => r with { Name = seen[r.Code] }).ToList();
        foreach (var (code, name) in seen)
            if (next.Count < MaxIncoming && next.All(r => r.Code != code)) next.Add(new FriendRequest(code, name));
        var changed = !next.SequenceEqual(_incoming) || !yes.SetEquals(_yes) || !no.SetEquals(_no);
        _incoming.Clear();
        _incoming.AddRange(next);
        _yes.Clear();
        _yes.UnionWith(yes);
        _no.Clear();
        _no.UnionWith(no);
        if (changed) Revision++;
        foreach (var request in next)
            if (_announced.Count < 64 && _announced.Add(request.Code)) Requested?.Invoke(request);
    }

    private void Changed(bool save)
    {
        Revision++;
        if (save) Save();
    }

    private void Save()
    {
        if (_path is null) return;
        WorldStorage.WriteAtomic(_path, JsonSerializer.SerializeToUtf8Bytes(_friends.Select(f => new Saved(f.Code, f.Name)).ToList()));
        WorldStorage.WriteAtomic(WaitingPath, JsonSerializer.SerializeToUtf8Bytes(new Waiting(_pending, _refused, _removed)));
    }
}
