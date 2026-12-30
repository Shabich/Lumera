using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Revenir dans un monde qu'un ami tient ouvert : on le rejoint, au lieu d'ouvrir sa copie de son côté.</summary>
public sealed partial class Main
{
    /// <summary>La partie ouverte par un ami dont on a déjà été prévenu.</summary>
    private Game? _warned;

    private OnlineFriend? FriendHosting(string worldId) => _online?.Friends.HostingWorld(worldId);

    private bool OfferFriendsGame(string folder)
    {
        var name = Path.GetFileName(folder);
        var id = Worlds().FirstOrDefault(w => Path.GetFileName(w.Folder) == name).Meta?.Id ?? "";
        if (FriendHosting(id) is not { Lobby: { } lobby } friend) return false;
        var box = Screen($"{friend.Name} joue dans ce monde", 560);
        AddButton(box, "Rejoindre", () => JoinOnline(lobby));
        AddButton(box, "Jouer seul (les deux copies s'écartent)", () => PlayAlone(folder));
        AddButton(box, "Retour", () => ShowMenu());
        return true;
    }

    /// <summary>En solo, si un ami ouvre ce monde (ou si on ne le savait pas encore au lancement), on le dit.</summary>
    private void WarnAboutFriendsGame()
    {
        if (_game is null || _game == _warned || _game.Session is not null) return;
        if (FriendHosting(_game.World.Storage?.Meta.Id ?? "") is not { } friend) return;
        _warned = _game;
        _game.Announce($"{friend.Name} joue dans ce monde. Quitte puis « Continuer » pour le rejoindre.");
    }
}
