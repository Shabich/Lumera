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
    /// <summary>La liste d'amis affichée, comment la redessiner, et l'état qu'elle montre.</summary>
    private Control? _live;
    private Action? _fill;
    private (bool Ready, string Status, int Revision, int Guests) _shown;
    private bool _onlineJoin;
    /// <summary>L'écran « Mes amis » en entier est affiché (et non le bandeau).</summary>
    private bool _onFriends;
    /// <summary>La demande par pseudo#tag, gardée quand l'écran se redessine.</summary>
    private string _soughtText = "", _soughtNote = "";
    private IReadOnlyList<FoundPlayer> _sought = [];
    private bool _seeking;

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
        // Le joueur s'est montré une fois : on pourra recevoir ses demandes dès le prochain lancement.
        _online.Friends.Remember();
        // En jeu, la souris est prise : on prévient, et les boutons sont dans le menu (Échap).
        _online.Friends.Invited += friend => _game?.Announce($"{friend.Name} t'invite à jouer ! Appuie sur Échap pour répondre.");
        _online.Friends.Requested += request => _game?.Announce($"{request.Name} veut être ton ami. Appuie sur Échap pour répondre.");
        _online.Friends.Accepted += friend => Tell($"{Named(friend)} a accepté : vous êtes amis !");
        _online.Friends.Refused += pending => Tell($"{Named(pending)} n'a pas accepté ta demande.");
        return _online;

        void Tell(string text)
        {
            _soughtNote = text;
            _game?.Announce(text);
        }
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

    /// <summary>Au lancement : se montrer en ligne seulement si l'on a déjà ouvert « Mes amis » par Internet.</summary>
    private void StartOnlineIfFriends()
    {
        if (File.Exists(Path.Combine(DataFolder, "friends.json"))) Online();
    }

    private void OnlineStep()
    {
        if (_online is null) return;
        var friends = _online.Friends;
        friends.MyName = _playerName;
        var host = _game?.Session as HostSession;
        friends.Open = host is not null;
        friends.InGame = _game is not null;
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

        // La liste se redessine quand quelque chose change, sauf pendant qu'on tape.
        if (_live is { } view && IsInstanceValid(view) && !view.IsQueuedForDeletion() && _shown != State() &&
            !(GetViewport().GuiGetFocusOwner() is LineEdit { Text.Length: > 0 } typing && view.IsAncestorOf(typing)))
            Redraw();
    }

    private (bool, string, int, int) State() => _online is { } node
        ? (node.Online.Ready, node.Online.Status, node.Friends.Revision, (_game?.Session as HostSession)?.GuestCount ?? -1)
        : default;

    private void Watching(Control view, Action fill)
    {
        (_live, _fill) = (view, fill);
        Redraw();
    }

    private void Redraw()
    {
        if (_live is not { } view || !IsInstanceValid(view) || view.IsQueuedForDeletion()) return;
        foreach (var child in view.GetChildren())
        {
            view.RemoveChild(child);
            child.QueueFree();
        }
        _shown = State();
        _fill?.Invoke();
    }

    private static string Named(OnlineFriend friend) => friend.Name.Length > 0 ? friend.Name : OnlineFriends.Pretty(friend.Code);
    private static string Named(PendingFriend pending) =>
        pending.Name.Length == 0 ? OnlineFriends.Pretty(pending.Code) : pending.Tag.Length > 0 ? $"{pending.Name}#{pending.Tag}" : pending.Name;

    /// <summary>Les invitations à jouer et les demandes d'ami : ce qui attend une réponse.</summary>
    private void Notices(VBoxContainer box, OnlineFriends friends)
    {
        foreach (var friend in friends.All.Where(f => f is { InvitesMe: true, Ignored: false, Lobby: not null }))
            Card(box, $"{Named(friend)} t'invite à jouer !", "Rejoindre", () => JoinFriend(friend.Lobby!),
                "Ignorer", () => friends.Ignore(friend.Code));
        foreach (var request in friends.Incoming)
            Card(box, $"{request.Name} veut être ton ami.", "Accepter",
                () => _soughtNote = friends.Accept(request.Code) ?? $"Vous êtes amis, {request.Name} et toi !",
                "Refuser", () => friends.Refuse(request.Code));
    }

    private void Card(VBoxContainer box, string text, string yes, Action onYes, string no, Action onNo)
    {
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", Theming.Slot(Theming.Gold, new Color("1d1e22ee"), 8));
        box.AddChild(card);
        var column = new VBoxContainer();
        card.AddChild(column);
        var said = Note(text, 18);
        said.AddThemeColorOverride("font_color", Colors.White);
        column.AddChild(said);
        var row = new HBoxContainer();
        column.AddChild(row);
        PixelUi.MakeGreen(AddSmall(row, yes, () => Then(onYes)));
        AddSmall(row, no, () => Then(onNo));

        void Then(Action action)
        {
            action();
            // « Rejoindre » a changé d'écran : la liste n'est plus là, il n'y a rien à redessiner.
            Redraw();
        }
    }

    private static Button AddSmall(Container box, string text, Action action)
    {
        var button = new Button { Text = text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.Pressed += action;
        box.AddChild(button);
        return button;
    }

    /// <summary>
    /// Les amis, les connectés d'abord. <paramref name="full"/> : l'écran entier, où l'on peut aussi retirer un ami
    /// et annuler une demande.
    /// </summary>
    private void Roster(VBoxContainer box, OnlineFriends friends, bool full)
    {
        var host = _game?.Session as HostSession;
        var guest = _game?.Session is ClientSession;
        if (friends.All.Count == 0) box.AddChild(Note("Aucun ami pour l'instant.\nAjoute-en un avec son pseudo#tag.", 16));
        else if (guest) box.AddChild(Note("Seul l'hôte peut inviter dans ce monde.", 14));
        foreach (var friend in friends.All.OrderByDescending(f => f.InvitesMe).ThenByDescending(f => f.Online).ThenBy(f => f.Name))
        {
            var name = Named(friend);
            var here = _game?.Session?.Others.Values.Any(o => o.Name == friend.Name) == true;
            var (state, color) = here ? ("avec toi", Theming.Gold)
                : friend.InvitesMe ? ("t'invite", Theming.Gold)
                : friend.Playing ? ("partie ouverte", Theming.Turquoise)
                : friend.InGame ? ("en jeu", Theming.Turquoise)
                : friend.Online ? ("en ligne", new Color("62c47a"))
                : ("hors ligne", new Color("8a8c92"));
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            box.AddChild(row);
            var text = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            text.AddThemeConstantOverride("separation", 0);
            row.AddChild(text);
            text.AddChild(new Label { Text = name, ClipText = true });
            var status = new Label { Text = $"● {state}" };
            status.AddThemeFontSizeOverride("font_size", 14);
            status.AddThemeColorOverride("font_color", color);
            text.AddChild(status);

            if (_game is null && friend is { Playing: true, Lobby: { } lobby }) AddButton(row, "Rejoindre", () => JoinFriend(lobby));
            if (_game is not null && !guest && !here && friend.Online)
            {
                if (friends.IsInvited(friend.Code)) row.AddChild(new Label { Text = "invité ✓" });
                else if (host is { GuestCount: >= Protocol.MaxPlayers - 1 }) row.AddChild(new Label { Text = "complet" });
                else AddButton(row, "Inviter", () => InviteFriend(friend));
            }
            if (full) AddButton(row, "Retirer", () =>
            {
                friends.Remove(friend.Code);
                // Retiré aussi des mondes : il ne doit plus pouvoir y entrer.
                Expel(key => OnlineFriends.CodeOf(key) == friend.Code);
                _soughtNote = $"{name} a été retiré.";
                Redraw();
            });
        }

        foreach (var pending in friends.Pending)
        {
            var row = new HBoxContainer();
            box.AddChild(row);
            var waiting = Note($"{Named(pending)} : en attente{(pending.Code.Length == 0 ? " (pas encore en ligne)" : "")}", 14);
            (waiting.HorizontalAlignment, waiting.SizeFlagsHorizontal) = (HorizontalAlignment.Left, Control.SizeFlags.ExpandFill);
            row.AddChild(waiting);
            if (full) AddButton(row, "Annuler", () =>
            {
                friends.Cancel(pending);
                Redraw();
            });
        }
    }

    /// <summary>Inviter dans le monde ouvert : s'il était à un seul joueur, il s'ouvre maintenant.</summary>
    private void InviteFriend(OnlineFriend friend)
    {
        if (_game is null || _game.Session is ClientSession || Online() is not { } node) return;
        if (_game.Session is not HostSession && OpenToFriends(HostSession.NewCode()) is { } problem) _soughtNote = problem;
        else
        {
            node.Friends.Open = true;
            node.Friends.Invite(friend.Code);
            _soughtNote = $"Invitation envoyée à {Named(friend)} (elle arrive en quelques secondes).";
        }
        // Le menu pause aussi change : la partie est peut-être ouverte maintenant.
        if (_onFriends) Redraw();
        else ShowMenu();
    }

    /// <summary>Rejoindre un ami, même depuis un de nos mondes (qui est alors sauvegardé et fermé).</summary>
    private void JoinFriend(OnlineLobby lobby)
    {
        if (_connecting is not null || _joining is not null) return;
        if (_game is not null) CloseGame();
        JoinOnline(lobby);
    }

    /// <summary>
    /// « Mes amis », à droite de l'accueil et de la pause : qui est là, les demandes, les invitations.
    /// </summary>
    private void FriendsBanner()
    {
        var panel = new PanelContainer { Theme = GetWindow().Theme };
        panel.AddThemeStyleboxOverride("panel", Theming.Slot(new Color("55575e"), new Color("141519e8"), 10));
        (panel.AnchorLeft, panel.AnchorRight, panel.AnchorBottom) = (1, 1, 1);
        (panel.OffsetLeft, panel.OffsetRight, panel.OffsetTop, panel.OffsetBottom) = (-340, -16, 24, -48);
        _menu.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        panel.AddChild(column);
        var title = Centered(Theming.Title("Mes amis"));
        column.AddChild(title);
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        column.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(list);
        AddMedium(column, "Ajouter un ami", () => ShowFriends());

        Watching(list, () =>
        {
            if (_online is not { } node)
            {
                list.AddChild(Note("Ajoute un ami avec son pseudo#tag :\nvous pourrez jouer ensemble par Internet.", 16));
                return;
            }
            var online = node.Friends.All.Count(f => f.Online);
            title.Text = online > 0 ? $"Mes amis ({online} en ligne)" : "Mes amis";
            if (!node.Online.Ready) list.AddChild(Note(node.Online.Status, 14));
            if (_soughtNote.Length > 0 && _game is not null) list.AddChild(Note(_soughtNote, 14));
            Notices(list, node.Friends);
            Roster(list, node.Friends, full: false);
        });
    }

    /// <summary>Ajouter par pseudo#tag : on cherche, et si le joueur n'est pas là, la demande attend.</summary>
    private async void Seek(OnlineFriends friends)
    {
        if (_seeking) return;
        _sought = [];
        if (OnlineFriends.ParseHandle(_soughtText) is not { } handle)
            _soughtNote = $"Écris le pseudo, un « # » et les {OnlineFriends.TagLength} chiffres.";
        else
        {
            (_seeking, _soughtNote) = (true, "Recherche…");
            Redraw();
            var found = await friends.Lookup(handle.Name, handle.Tag);
            _seeking = false;
            if (found is [var player]) Ask(friends, player);
            else if (found is { Count: > 1 })
                (_sought, _soughtNote) = (found, "Plusieurs joueurs : demande à ton ami son code ami pour choisir.");
            else if (friends.RequestLater(handle.Name, handle.Tag) is { } problem) _soughtNote = problem;
            else (_soughtText, _soughtNote) = ("", $"{handle.Name} n'est pas en ligne : ta demande partira dès qu'il sera là.");
        }
        Redraw();
    }

    private void Ask(OnlineFriends friends, FoundPlayer player)
    {
        var problem = friends.Request(player.Code, player.Name);
        _soughtNote = problem ?? (friends.All.Any(f => f.Code == player.Code)
            ? $"Vous êtes amis, {player.Name} et toi !"
            : $"Demande envoyée à {player.Name}. Vous serez amis s'il accepte.");
        if (problem is null) (_soughtText, _sought) = ("", []);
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
