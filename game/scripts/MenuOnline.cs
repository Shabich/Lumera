using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Les amis par Internet : connexion, liste, invitations, partie à rejoindre.</summary>
public sealed partial class Main
{
    private OnlineNode? _online;
    private string _onlineProblem = "";
    private bool _onlineTried;
    /// <summary>La partie ouverte qui écoute déjà Internet.</summary>
    private HostSession? _listening;
    /// <summary>L'écran « Amis » affiché, et l'état qu'il montre.</summary>
    private Control? _friendsScreen;
    private (bool Ready, string Status, int Revision) _shown;
    private bool _onlineJoin;

    /// <summary>Démarre la connexion à Internet, une seule fois.</summary>
    private OnlineNode? Online()
    {
        if (_onlineTried) return _online;
        _onlineTried = true;
        // Les captures automatiques ne se connectent pas, sauf si on le demande (--internet=1).
        if (Argument("capture") is not null && Argument("internet") is null)
        {
            _onlineProblem = "Internet coupé pendant les captures.";
            return null;
        }
        _online = OnlineNode.Start(_playerName, _identity, DataFolder, out _onlineProblem);
        if (_online is null) return null;
        AddChild(_online);
        _online.Friends.Invited += friend =>
        {
            var text = $"{friend.Name} t'invite à jouer ! (écran « Amis » de l'accueil)";
            if (_game is not null) _game.Announce(text);
            else if (_onHome) ShowMenu(text);
        };
        return _online;
    }

    /// <summary>Après un changement d'identité : la connexion repartira avec la nouvelle.</summary>
    private void RestartOnline()
    {
        _online?.QueueFree();
        (_online, _listening, _onlineTried) = (null, null, false);
    }

    /// <summary>Le programme se ferme : la partie d'abord, puis la connexion, puis le SDK.</summary>
    private void CloseOnline()
    {
        if (_online is null) return;
        CloseRelay();
        _online.Online.Dispose();
        Lumera.Eos.EosService.Shutdown();
    }

    /// <summary>Au lancement : se montrer en ligne seulement si l'on a déjà des amis par Internet.</summary>
    private void StartOnlineIfFriends()
    {
        if (OnlineFriends.Any(Path.Combine(DataFolder, "friends.json"))) Online();
    }

    private void OnlineStep()
    {
        if (_online is null) return;
        var friends = _online.Friends;
        friends.MyName = _playerName;
        var host = _game?.Session as HostSession;
        friends.Open = host is not null;
        friends.Extra = () => _relay?.Card() ?? [];
        // Qui peut entrer chez nous : les membres de ce monde et nos amis, seulement quand la partie est ouverte.
        _online.Door.Allowed = host is null ? null : key => host.Members.Contains(key) || friends.IsFriend(key);
        if (host is null) _listening = null;
        else if (host != _listening && _online.Online.Ready)
        {
            _listening = host;
            host.Trusted = friends.IsFriend;
            host.Listen(new PeerHub(_online.Online, _online.Door.Admits, Protocol.MaxFromGuest));
        }

        // L'écran se redessine quand quelque chose change, sauf pendant qu'on tape.
        if (_friendsScreen is { } screen && IsInstanceValid(screen) && !screen.IsQueuedForDeletion() &&
            _shown != (_online.Online.Ready, _online.Online.Status, friends.Revision) &&
            GetViewport().GuiGetFocusOwner() is not LineEdit { Text.Length: > 0 })
            ShowFriends();
    }

    private void OnlineSection(VBoxContainer box)
    {
        _friendsScreen = box;
        box.AddChild(Centered(Theming.Title("Par Internet")));
        if (Online() is not { } node)
        {
            box.AddChild(Note(_onlineProblem, 16));
            return;
        }
        var friends = node.Friends;
        _shown = (node.Online.Ready, node.Online.Status, friends.Revision);
        box.AddChild(Note(node.Online.Status, 16));

        var mine = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        box.AddChild(mine);
        mine.AddChild(new Label { Text = $"Mon code ami : {OnlineFriends.Pretty(friends.MyCode)}" });
        AddButton(mine, "Copier", () => DisplayServer.ClipboardSet(OnlineFriends.Pretty(friends.MyCode)));

        var add = new HBoxContainer();
        box.AddChild(add);
        var field = new LineEdit { PlaceholderText = "Code d'un ami", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        add.AddChild(field);
        AddButton(add, "Ajouter", () => ShowFriends(friends.Add(field.Text) ?? "Ami ajouté. Il doit aussi ajouter ton code."));

        var host = _game?.Session as HostSession;
        foreach (var friend in friends.All.OrderByDescending(f => f.InvitesMe).ThenByDescending(f => f.Online).ThenBy(f => f.Name))
        {
            var row = new HBoxContainer();
            box.AddChild(row);
            var name = friend.Name.Length > 0 ? friend.Name : OnlineFriends.Pretty(friend.Code);
            var state = friend.InvitesMe ? "● t'invite" : friend.Playing ? "● joue" : friend.Online ? "● en ligne" : "hors ligne";
            row.AddChild(new Label { Text = $"{name}  {state}", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true });
            if (_game is null && friend is { Playing: true, Lobby: { } lobby })
                AddButton(row, "Rejoindre", () => JoinOnline(lobby));
            if (host is not null)
            {
                if (friends.IsInvited(friend.Code)) row.AddChild(new Label { Text = "invité" });
                else AddButton(row, "Inviter", () =>
                {
                    friends.Invite(friend.Code);
                    ShowFriends($"{name} verra ton invitation s'il a ajouté ton code.");
                });
            }
            AddButton(row, "Retirer", () =>
            {
                friends.Remove(friend.Code);
                // Retiré aussi des mondes : il ne doit plus pouvoir y entrer.
                Expel(key => OnlineFriends.CodeOf(key) == friend.Code);
                ShowFriends($"{name} a été retiré.");
            });
        }
        AddButton(box, "Actualiser", () =>
        {
            friends.Refresh();
            ShowFriends();
        });
    }

    /// <summary>Retire de tous les mondes les personnes désignées (et les déconnecte).</summary>
    private void Expel(Func<string, bool> who)
    {
        var host = _game?.Session as HostSession;
        foreach (var world in WorldCatalog.List(WorldsFolder))
        {
            var folder = Path.Combine(WorldsFolder, world.Folder);
            var open = host is not null && _game!.World.Storage!.Folder == folder;
            var members = open ? host!.Members : new Members(MembersFile(folder));
            foreach (var key in members.Active.Select(m => m.Key).Where(k => k != _identity.PublicKey && who(k)).ToList())
                if (open) host!.Expel(key);
                else members.Remove(key);
        }
    }

    private void JoinOnline(OnlineLobby lobby)
    {
        if (_online is null || _connecting is not null || _joining is not null) return;
        (_address, _code, _onlineJoin) = ("", "", true);
        _connecting = Connect(_online, lobby);
        ShowWaiting("Connexion à la partie de ton ami…", CancelJoin);

        async Task<ClientSession> Connect(OnlineNode node, OnlineLobby to)
        {
            if (await node.Online.Join(to, node.Friends.Badge(node.Online.UserId)) is { } problem)
                throw new InvalidOperationException(problem);
            var link = PeerHub.Connect(node.Online, to.Owner, Protocol.MaxMessage, node.Online.Leave);
            return ClientSession.Over(link, "", _playerName, _identity, _settings.Look);
        }
    }
}
