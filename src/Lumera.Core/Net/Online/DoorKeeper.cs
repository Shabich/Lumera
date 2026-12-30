namespace Lumera.Core.Net;

/// <summary>
/// Le gardien de notre salon. N'importe quel programme ayant les clés du jeu peut entrer dans un salon
/// public : le gardien met dehors qui n'a rien à y faire, et aucune liaison n'est ouverte avec lui.
/// Pour rester, il faut montrer un insigne signé avec une identité autorisée (membre du monde ou ami).
/// La partie revérifie ensuite cette identité (<see cref="HostSession"/>).
/// </summary>
public sealed class DoorKeeper
{
    /// <summary>Le temps que l'insigne d'un nouvel arrivant nous parvienne.</summary>
    public const double Grace = 10;

    private readonly IOnline _online;
    private readonly Dictionary<string, double> _waiting = [];

    public DoorKeeper(IOnline online)
    {
        _online = online;
        online.Accepts = Admits;
    }

    /// <summary>Quelle identité peut entrer. Null : personne (notre partie est fermée).</summary>
    public Func<string, bool>? Allowed { get; set; }

    public bool Admits(string peer) =>
        Allowed is { } allowed && _online.IsMember(peer) &&
        OnlineFriends.ProvenKey(_online.MemberBadge(peer), peer) is { } key && allowed(key);

    public void Tick(double delta)
    {
        var present = _online.Guests;
        foreach (var gone in _waiting.Keys.Where(k => !present.Contains(k)).ToList()) _waiting.Remove(gone);
        foreach (var peer in present)
        {
            if (Admits(peer))
            {
                _waiting.Remove(peer);
                continue;
            }
            var since = _waiting.GetValueOrDefault(peer) + delta;
            _waiting[peer] = since;
            if (since < Grace) continue;
            _waiting.Remove(peer);
            _online.Kick(peer);
        }
    }
}
