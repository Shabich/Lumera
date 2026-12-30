namespace Lumera.Core.Net;

/// <summary>
/// Une liaison avec un autre joueur, quel que soit le chemin (réseau local, adresse IP, Internet).
/// Les messages envoyés sont ceux de <see cref="Protocol.Build"/> (longueur puis contenu) ; les messages reçus
/// sont rendus sans la longueur. Ils arrivent entiers et dans l'ordre.
/// </summary>
public interface ILink : IDisposable
{
    bool Closed { get; }
    /// <summary>Messages pas encore partis : permet de ne pas noyer une liaison lente.</summary>
    int Waiting { get; }
    void AllowUpTo(int bytes);
    void Send(byte[] message);
    bool TryReceive(out byte[] message);
    /// <summary>Envoie ce qui reste (par exemple la raison d'un refus) puis ferme.</summary>
    void CloseAfterSending();
}

/// <summary>Une porte par laquelle des invités arrivent chez l'hôte.</summary>
public interface ILinkSource : IDisposable
{
    bool TryAccept(out ILink link);
}
