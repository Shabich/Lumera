namespace Lumera.Core.Net;

/// <summary>Des paquets entre joueurs, repérés par leur identifiant en ligne. Livrés dans l'ordre.</summary>
public interface IPeerNet
{
    /// <summary>Taille maximale d'un paquet.</summary>
    int MaxPacket { get; }
    /// <summary>Faux : la file d'envoi est pleine, réessayer plus tard.</summary>
    bool Send(string peer, byte[] packet);
    bool TryReceive(out string peer, out byte[] packet);
    /// <summary>Ce joueur est parti (liaison coupée ou salon quitté).</summary>
    event Action<string>? PeerLost;
}

/// <summary>Le salon d'un joueur : qui le tient et ce qu'il y affiche.</summary>
public sealed record OnlineLobby(string Id, string Owner, IReadOnlyDictionary<string, string> Card);

/// <summary>
/// Le service en ligne, remplaçable (Epic Online Services aujourd'hui). Il ne connaît ni les amis ni le jeu :
/// seulement un salon à soi, la recherche de salons et les paquets. Tout se passe sur le fil principal,
/// les tâches avancent quand on appelle <see cref="Tick"/>.
/// </summary>
public interface IOnline : IPeerNet, IDisposable
{
    bool Ready { get; }
    /// <summary>Une phrase simple pour le joueur.</summary>
    string Status { get; }
    /// <summary>Notre identifiant en ligne, une fois <see cref="Ready"/>.</summary>
    string UserId { get; }
    void Tick();
    /// <summary>Crée ou met à jour notre salon.</summary>
    Task<bool> Publish(IReadOnlyDictionary<string, string> card);
    /// <summary>Les salons dont la fiche porte l'un de ces codes ; null si la recherche a échoué.</summary>
    Task<IReadOnlyList<OnlineLobby>?> Find(IReadOnlyList<string> codes);
    /// <summary>Les salons dont la fiche porte ce tag (voir <see cref="OnlineFriends.TagOf"/>) ; null si échec.</summary>
    Task<IReadOnlyList<OnlineLobby>?> FindTag(string tag);
    /// <summary>Les salons qui demandent ce code en ami (case « REQ » + code) ; null si échec.</summary>
    Task<IReadOnlyList<OnlineLobby>?> FindRequests(string code);
    /// <summary>
    /// Entre dans le salon d'un ami en y montrant notre insigne (voir <see cref="OnlineFriends.Badge"/>).
    /// Renvoie un message d'erreur, ou null.
    /// </summary>
    Task<string?> Join(OnlineLobby lobby, IReadOnlyDictionary<string, string> badge);
    /// <summary>Quitte le salon de l'ami (pas le nôtre).</summary>
    void Leave();
    /// <summary>Ce joueur est-il dans notre salon ou dans celui que nous avons rejoint ?</summary>
    bool IsMember(string peer);
    /// <summary>Qui d'autre que nous est dans notre salon.</summary>
    IReadOnlyList<string> Guests { get; }
    /// <summary>L'insigne que ce membre de notre salon y a posé (vide s'il n'en a pas).</summary>
    IReadOnlyDictionary<string, string> MemberBadge(string peer);
    /// <summary>Le met dehors de notre salon.</summary>
    void Kick(string peer);
    /// <summary>Avec qui le service peut ouvrir une liaison directe. Null : personne.</summary>
    Func<string, bool>? Accepts { get; set; }
}
