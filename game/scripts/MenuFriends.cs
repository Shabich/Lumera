using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>L'écran « Mes amis » en entier, et ses réglages avancés.</summary>
public sealed partial class Main
{
    private void ShowFriends(string? message = null)
    {
        var box = Screen("Mes amis", 620);
        _onFriends = true;
        if (message is not null) box.AddChild(Note(message, 16));
        if (Online() is not { } node)
        {
            box.AddChild(Note(_onlineProblem, 16));
            AddButton(box, "Avancé (adresse, code)…", () => ShowAdvanced());
            AddButton(box, "Retour", () => ShowMenu());
            return;
        }
        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 10);
        box.AddChild(body);
        AddButton(box, "Avancé (code ami, adresse, identité)…", () => ShowAdvanced());
        AddButton(box, "Retour", () => ShowMenu());

        var friends = node.Friends;
        Watching(body, () =>
        {
            body.AddChild(Note(node.Online.Status, 14));

            var handle = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            body.AddChild(handle);
            handle.AddChild(new Label { Text = $"Mon pseudo : {friends.MyHandle}" });
            AddButton(handle, "Copier", () => DisplayServer.ClipboardSet(friends.MyHandle));

            var add = new HBoxContainer();
            body.AddChild(add);
            var field = new LineEdit
            {
                PlaceholderText = "Ajouter un ami : Alex#482913", Text = _soughtText,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            field.TextChanged += text => _soughtText = text;
            field.TextSubmitted += _ => Seek(friends);
            add.AddChild(field);
            AddButton(add, "Envoyer la demande", () => Seek(friends));
            if (_soughtNote.Length > 0) body.AddChild(Note(_soughtNote, 16));
            foreach (var player in _sought)
            {
                var row = new HBoxContainer();
                body.AddChild(row);
                row.AddChild(new Label
                {
                    Text = $"{player.Name}#{player.Tag}  (code {OnlineFriends.Pretty(player.Code)})",
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true,
                });
                AddButton(row, "Demander", () =>
                {
                    Ask(friends, player);
                    Redraw();
                });
            }

            Notices(body, friends);
            body.AddChild(new HSeparator());
            Roster(body, friends, full: true);
        });
    }

    /// <summary>Le code ami, l'adresse, les compagnons de mes mondes et l'identité.</summary>
    private void ShowAdvanced(string? message = null)
    {
        var box = Screen("Amis : avancé", 620);
        if (message is not null) box.AddChild(Note(message, 16));
        var host = _game?.Session as HostSession;

        if (_online is { } node)
        {
            var friends = node.Friends;
            var mine = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            box.AddChild(mine);
            mine.AddChild(new Label { Text = $"Mon code ami : {OnlineFriends.Pretty(friends.MyCode)}" });
            AddButton(mine, "Copier", () => DisplayServer.ClipboardSet(OnlineFriends.Pretty(friends.MyCode)));

            var add = new HBoxContainer();
            box.AddChild(add);
            var field = new LineEdit { PlaceholderText = "Code d'un ami", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            add.AddChild(field);
            AddButton(add, "Envoyer la demande", () =>
                ShowAdvanced(friends.Request(field.Text) ?? "Demande envoyée. Vous serez amis s'il accepte."));
            AddButton(box, "Actualiser", () =>
            {
                friends.Refresh();
                ShowAdvanced();
            });
        }

        if (_game?.Session is { } session)
        {
            box.AddChild(Centered(Theming.Title("Dans cette partie")));
            if (session.Others.Count == 0) box.AddChild(Note("Personne pour l'instant."));
            foreach (var line in _game.Companions()) box.AddChild(Centered(new Label { Text = line }));
        }

        box.AddChild(Centered(Theming.Title("Joueurs de mes mondes")));
        // Une personne n'apparaît qu'une fois, même si elle est de plusieurs mondes.
        var known = new Dictionary<string, (string Name, List<WorldEntry> Worlds)>();
        foreach (var world in WorldCatalog.List(WorldsFolder))
        {
            var folder = Path.Combine(WorldsFolder, world.Folder);
            var members = host is not null && _game!.World.Storage!.Folder == folder ? host.Members : new Members(MembersFile(folder));
            foreach (var friend in members.Active.Where(m => m.Key != _identity.PublicKey))
            {
                if (!known.TryGetValue(friend.Key, out var entry)) known[friend.Key] = entry = (friend.Name, []);
                entry.Worlds.Add(world);
            }
        }
        if (known.Count == 0) box.AddChild(Note("Personne n'a encore joué dans tes mondes."));

        foreach (var (key, friend) in known.OrderBy(f => f.Value.Name))
        {
            var row = new HBoxContainer();
            box.AddChild(row);
            var here = _game?.Session?.Others.Values.Any(o => o.Name == friend.Name) == true;
            var text = new Label
            {
                Text = $"{friend.Name}{(here ? "  ● ici" : "")}\n{string.Join(", ", friend.Worlds.Select(w => w.Name))}",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true,
            };
            row.AddChild(text);
            // Sa partie, si on y est déjà allé : on regarde si elle est ouverte.
            var joinable = friend.Worlds.FirstOrDefault(w => File.Exists(AddressFile(Path.Combine(WorldsFolder, w.Folder))));
            if (_game is null && joinable is not null)
            {
                var address = File.ReadAllText(AddressFile(Path.Combine(WorldsFolder, joinable.Folder)));
                var join = new Button { Text = "Recherche…", Disabled = true };
                join.Pressed += () =>
                {
                    if (_connecting is not null || _joining is not null) return;
                    (_address, _code) = (address, "");
                    Connect();
                };
                row.AddChild(join);
                Watch(join, address);
            }
            AddButton(row, "Retirer", () =>
            {
                _online?.Friends.Remove(OnlineFriends.CodeOf(key));
                foreach (var world in friend.Worlds)
                {
                    var folder = Path.Combine(WorldsFolder, world.Folder);
                    if (host is not null && _game!.World.Storage!.Folder == folder) host.Expel(key);
                    else new Members(MembersFile(folder)).Remove(key);
                }
                ShowAdvanced($"{friend.Name} a été retiré.");
            });
        }

        if (_game is null)
        {
            AddButton(box, "Rejoindre avec une adresse et un code", ShowJoin);
            AddButton(box, "Mon identité (changer d'ordinateur)…", () => ShowIdentity());
        }
        AddButton(box, "Retour", () => ShowFriends());
    }

    /// <summary>Met à jour le bouton quand la réponse arrive, si l'écran est toujours là.</summary>
    private static async void Watch(Button button, string address)
    {
        var open = await Friends.IsOpen(address);
        if (!IsInstanceValid(button)) return;
        // Fermée : on peut quand même essayer, le réseau a pu être lent.
        button.Disabled = false;
        button.Text = open ? "● Rejoindre" : "Essayer (fermée ?)";
    }

    private void ShowIdentity(string? message = null)
    {
        var box = Screen("Mon identité", 460);
        if (message is not null) box.AddChild(Note(message, 16));
        box.AddChild(Note("Pour changer d'ordinateur : ton identité et tes mondes\ndans un fichier protégé. Ne le partage jamais.", 16));
        var secret = new LineEdit { PlaceholderText = $"Mot de passe ({IdentityArchive.MinPassword} caractères au moins)", Secret = true };
        secret.TextChanged += text => _password = text;
        _password = "";
        box.AddChild(secret);
        AddButton(box, "Exporter mon identité…", () => PickFile(FileDialog.FileModeEnum.SaveFile, file =>
        {
            IdentityArchive.Export(DataFolder, file, _password);
            return "Exporté. Garde ce fichier et le mot de passe en lieu sûr.";
        }));
        AddButton(box, "Importer une identité…", () => PickFile(FileDialog.FileModeEnum.OpenFile, file =>
        {
            IdentityArchive.Import(DataFolder, file, _password);
            _identity = Identity.LoadOrCreate(Path.Combine(DataFolder, "identity.key"));
            LoadProfile(false);
            RestartOnline();
            return "Identité importée. L'ancienne est gardée de côté.";
        }));
        AddButton(box, "Retour", () => ShowAdvanced());
    }
}
