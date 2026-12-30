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
    /// <summary>Sa partie est ouverte : on peut le rejoindre s'il nous a ajouté ou invité.</summary>
    public bool Playing { get; set; }
    public bool InvitesMe { get; set; }
}

/// <summary>Un joueur trouvé par son pseudo et son tag : rien n'est accordé tant qu'on ne l'a pas ajouté.</summary>
public sealed record FoundPlayer(string Code, string Name, string Tag);

/// <summary>
/// La liste d'amis, les codes amis, qui est en ligne et les invitations : tout est à nous, le service en ligne
/// ne fait que porter les fiches. Le code ami est tiré de la clé publique du joueur (il le suit donc d'un
/// ordinateur à l'autre) et chaque fiche est signée : personne ne peut se faire passer pour un autre.
/// </summary>
public sealed class OnlineFriends
{
    public const int Max = 32, CodeLength = 12, TagLength = 6;
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    /// <summary>Le service limite le nombre de recherches et de mises à jour par minute.</summary>
    private const double RefreshSeconds = 20, PublishSeconds = 3;
    private const int CodesPerSearch = 4;

    private sealed record Saved(string Code, string Name);

    private readonly IOnline _online;
    private readonly Identity _identity;
    private readonly string? _path;
    private readonly List<OnlineFriend> _friends = [];
    private readonly HashSet<string> _invited = [];
    private string _published = "";
    private double _sincePublish = PublishSeconds, _sinceRefresh = RefreshSeconds;
    private Task<bool>? _publishing;
    private Task<IReadOnlyList<OnlineLobby>?>? _searching;
    private List<string> _asked = [];

    public OnlineFriends(IOnline online, Identity identity, string? path = null)
    {
        (_online, _identity, _path) = (online, identity, path);
        MyCode = CodeOf(identity.PublicKey);
        MyTag = TagOf(identity.PublicKey);
        if (path is null || !File.Exists(path)) return;
        try
        {
            foreach (var f in Read(path))
                if (Normalize(f.Code) is { } code && code != MyCode && _friends.All(x => x.Code != code) && _friends.Count < Max)
                    _friends.Add(new OnlineFriend { Code = code, Name = Protocol.CleanName(f.Name ?? "") });
        }
        catch (JsonException) { File.Copy(path, path + ".abime", overwrite: true); }
    }

    private static List<Saved> Read(string path) => JsonSerializer.Deserialize<List<Saved>>(File.ReadAllText(path)) ?? [];

    /// <summary>Y a-t-il au moins un ami enregistré ? (Sans ami, inutile de se connecter au lancement.)</summary>
    public static bool Any(string path)
    {
        try { return File.Exists(path) && Read(path).Count > 0; }
        catch (Exception e) when (e is JsonException or IOException) { return false; }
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

    /// <summary>Ajoute un ami. Renvoie un message d'erreur, ou null.</summary>
    public string? Add(string text)
    {
        if (Normalize(text) is not { } code) return "Ce code n'est pas valable (12 lettres et chiffres).";
        if (code == MyCode) return "C'est ton propre code.";
        if (_friends.Any(f => f.Code == code)) return "Tu as déjà cet ami.";
        if (_friends.Count >= Max) return $"Liste pleine ({Max} amis).";
        _friends.Add(new OnlineFriend { Code = code });
        _sinceRefresh = RefreshSeconds;
        Changed(save: true);
        return null;
    }

    public void Remove(string code)
    {
        _invited.Remove(code);
        if (_friends.RemoveAll(f => f.Code == code) > 0) Changed(save: true);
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
        };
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
    public void Refresh() => _sinceRefresh = RefreshSeconds;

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

        if (_searching is { IsCompleted: true } search)
        {
            _searching = null;
            if (search.IsCompletedSuccessfully && search.Result is { } found) Update(found);
            if (_asked.Count > 0) Search();
        }
        if (_searching is null && _sinceRefresh >= RefreshSeconds && _friends.Count > 0)
        {
            _sinceRefresh = 0;
            _asked = [.. _friends.Select(f => f.Code)];
            _found.Clear();
            Search();
        }
    }

    private readonly List<OnlineLobby> _found = [];
    private List<string> _current = [];

    private void Search()
    {
        _current = [.. _asked.Take(CodesPerSearch)];
        _asked.RemoveRange(0, _current.Count);
        _searching = _online.Find(_current);
    }

    /// <summary>L'ami qui a ce monde ouvert en ce moment, s'il y en a un.</summary>
    public OnlineFriend? HostingWorld(string worldId)
    {
        if (worldId.Length == 0) return null;
        var tag = Claim.Tag(worldId).ToString();
        return _friends.FirstOrDefault(f => f is { Playing: true, Lobby: { } lobby } && lobby.Card.GetValueOrDefault("W") == tag);
    }

    private void Update(IReadOnlyList<OnlineLobby> found)
    {
        var changed = false;
        foreach (var friend in _friends.Where(f => _current.Contains(f.Code)).ToList())
        {
            // Un vieux salon peut traîner après un plantage : on préfère celui où la partie est ouverte.
            var lobby = found.Where(l => Genuine(l, friend.Code))
                .OrderByDescending(l => l.Card.GetValueOrDefault("OPEN") == "1").FirstOrDefault();
            var playing = lobby?.Card.GetValueOrDefault("OPEN") == "1";
            var invites = playing && Join(lobby!.Card, "INV").Chunk(CodeLength).Any(c => new string(c) == MyCode);
            var name = lobby is not null && lobby.Card.TryGetValue("NAME", out var n) ? Protocol.CleanName(n) : friend.Name;
            var fresh = invites && !friend.InvitesMe;
            if (friend.Online != (lobby is not null) || friend.Playing != playing || friend.InvitesMe != invites || friend.Name != name)
                changed = true;
            var renamed = friend.Name != name;
            (friend.Lobby, friend.Playing, friend.InvitesMe, friend.Name) = (lobby, playing, invites, name);
            if (renamed) Save();
            if (fresh) Invited?.Invoke(friend);
        }
        if (changed) Revision++;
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
    }
}
