using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// La grande carte (M) et ses repères : un clic sur la carte en pose un, la liste à droite permet
/// d'en suivre, renommer, supprimer ou partager un.
/// </summary>
public sealed partial class MapScreen : CanvasLayer
{
    private const int Pixels = 320, Side = 300;
    /// <summary>À quelle distance (en pixels de la carte affichée) un clic désigne un point déjà là.</summary>
    private const float Near = 14;

    private readonly TextureRect _map = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
    };
    private readonly MapOverlay _over = new();
    private readonly byte[] _pixels = new byte[Pixels * Pixels * 4];
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly VBoxContainer _actions = new();
    private readonly CheckButton _beam = new() { Text = "Colonne de lumière", FocusMode = Control.FocusModeEnum.None };
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Side, 0) };
    private readonly Dictionary<string, Button> _rows = [];

    private WaypointBook _book = WaypointBook.Load(null);
    private IReadOnlyList<MapMark> _places = [];
    private WorldMap _world = new();
    private Vector3 _player;
    private (double X, double Z) _center;
    private double _zoom = 1;
    private string _listed = "";

    private string? _selected;
    /// <summary>La saisie d'un nom : un nouveau repère (à cette place) ou un repère qu'on renomme.</summary>
    private (string? Id, Vector3 At, int Color)? _form;
    private LineEdit? _name;
    private bool _confirming, _closeAfter;

    /// <summary>Envoie un repère aux amis ; null quand on joue seul.</summary>
    public Action<Waypoint>? Share { get; set; }
    public Func<bool> CanShare { get; set; } = () => false;
    public Func<bool> Blocked { get; set; } = () => false;
    public Action? Closed;
    /// <summary>Un changement : les cartes sont à redessiner tout de suite.</summary>
    public Action? Changed;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        Layer = 1;
        Visible = false;
        var root = new Control { Theme = Theming.Build(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(centre);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Theming.Panel(Theming.Turquoise, 10));
        centre.AddChild(panel);
        var across = new HBoxContainer();
        across.AddThemeConstantOverride("separation", 12);
        panel.AddChild(across);

        var left = new VBoxContainer();
        left.AddChild(_map);
        _map.AddChild(_over);
        _map.GuiInput += OnMapInput;
        var help = new Label { Text = "Clic : poser un repère · molette : zoom · M : fermer", HorizontalAlignment = HorizontalAlignment.Center };
        help.AddThemeFontSizeOverride("font_size", 12);
        left.AddChild(help);
        across.AddChild(left);

        var right = new VBoxContainer { CustomMinimumSize = new Vector2(Side, 0) };
        right.AddThemeConstantOverride("separation", 8);
        across.AddChild(right);
        right.AddChild(Theming.Title("Repères"));
        right.AddChild(Press("Ajouter ici", () => StartNew(_player)));
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        scroll.AddChild(_list);
        right.AddChild(scroll);
        right.AddChild(_actions);
        _status.AddThemeFontSizeOverride("font_size", 12);
        right.AddChild(_status);
        _beam.Toggled += on => { _book.ShowBeam(on); Changed?.Invoke(); };
        right.AddChild(_beam);
        GetViewport().SizeChanged += Fit;
        Fit();
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= Fit;

    /// <summary>La carte prend la place qui reste, carrée, sans dépasser de l'écran.</summary>
    private void Fit()
    {
        var screen = GetViewport().GetVisibleRect().Size;
        var side = Mathf.Clamp(Mathf.Min(screen.Y - 90, screen.X - Side - 80), 200, 640);
        _map.CustomMinimumSize = new Vector2(side, side);
    }

    public void Bind(WaypointBook book)
    {
        _book = book;
        _beam.SetPressedNoSignal(book.Beam);
    }

    public void Open()
    {
        Visible = true;
        _listed = "";
        _status.Text = "";
        _beam.SetPressedNoSignal(_book.Beam);
        Rebuild();
        Changed?.Invoke();
    }

    public void Close()
    {
        if (!Visible) return;
        Visible = false;
        _form = null;
        _confirming = _closeAfter = false;
        Closed?.Invoke();
    }

    public void Zoom(double factor)
    {
        _zoom = Math.Clamp(_zoom * factor, 0.5, 8);
        Changed?.Invoke();
    }

    /// <summary>Ouvre la saisie d'un nouveau repère. Avec <paramref name="closeAfter"/>, la carte se referme ensuite.</summary>
    public void StartNew(Vector3 at, bool closeAfter = false)
    {
        if (_book.All.Count >= WaypointBook.Max)
        {
            _status.Text = $"Ton carnet est plein ({WaypointBook.Max} repères) : supprimes-en un.";
            return;
        }
        _closeAfter = closeAfter;
        _selected = null;
        _confirming = false;
        _form = (null, at, _book.NextColor());
        Rebuild(_book.NextName());
    }

    /// <summary>Redessine la carte et met à jour les distances. Appelé quelques fois par seconde.</summary>
    public void Draw(WorldMap map, Vector3 player, float yaw, IReadOnlyList<MapMark> places)
    {
        (_world, _player, _places) = (map, player, places);
        if (!Visible) return;
        _center = (player.X, player.Z);
        map.Render(_pixels, Pixels, _center.X, _center.Z, _zoom);
        foreach (var place in places)
        {
            var (x, y, _) = Compass.Place(place.X - _center.X, place.Z - _center.Z, _zoom, Pixels, 4);
            Dot(Pixels / 2 + (int)x, Pixels / 2 + (int)y, 2, place.Color);
        }
        for (var step = 3; step <= 8; step++)
            Dot(Pixels / 2 - (int)Math.Round(Math.Sin(yaw) * step), Pixels / 2 - (int)Math.Round(Math.Cos(yaw) * step), 0, Colors.White);
        Dot(Pixels / 2, Pixels / 2, 2, Colors.White);
        var image = Image.CreateFromData(Pixels, Pixels, false, Image.Format.Rgba8, _pixels);
        if (_map.Texture is ImageTexture texture) texture.Update(image);
        else _map.Texture = ImageTexture.CreateFromImage(image);

        _over.Pins.Clear();
        var target = _book.Target;
        foreach (var w in _book.All)
            if (w.Id != target?.Id)
                _over.Pins.Add(new(OnScreen(w.X, w.Z), Color(w.Color), false, w.Id == _selected || _zoom < 4 ? w.Name : null));
        if (target is not null)
            _over.Pins.Add(new(OnScreen(target.X, target.Z), ColorOf(target), true, target.Name));
        if (_form is { Id: null } form)
            _over.Pins.Add(new(OnScreen(form.At.X, form.At.Z), Color(form.Color), true, null));
        // Le lieu choisi dans la liste se reconnaît à son nom.
        if (places.FirstOrDefault(p => p.Id == _selected) is { } chosen && chosen.Id != target?.Id)
            _over.Pins.Add(new(OnScreen(chosen.X, chosen.Z), chosen.Color, false, chosen.Name));
        _over.QueueRedraw();

        if (_form is null && Signature() != _listed) Rebuild();
        else Distances();
        if (_book.Error is { } error) _status.Text = $"Repères non enregistrés : {error}";

        void Dot(int px, int py, int radius, Color color)
        {
            for (var dy = -radius; dy <= radius; dy++)
            for (var dx = -radius; dx <= radius; dx++)
            {
                int ix = px + dx, iy = py + dy;
                if ((uint)ix >= Pixels || (uint)iy >= Pixels) continue;
                var i = (iy * Pixels + ix) * 4;
                (_pixels[i], _pixels[i + 1], _pixels[i + 2]) = ((byte)color.R8, (byte)color.G8, (byte)color.B8);
            }
        }
    }

    public static Color Color(int index) => new((uint)WaypointBook.Colors[index] << 8 | 0xff);

    private Color ColorOf(Waypoint target) =>
        _places.FirstOrDefault(p => p.Id == target.Id) is { } place ? place.Color : Color(target.Color);

    /// <summary>La place d'un point du monde sur la carte affichée, retenu au bord s'il est plus loin.</summary>
    public Vector2 OnScreen(double x, double z)
    {
        var shown = _map.Size.X / Pixels;
        var (px, py, _) = Compass.Place(x - _center.X, z - _center.Z, _zoom, Pixels, 5);
        return new Vector2((float)(Pixels / 2 + px), (float)(Pixels / 2 + py)) * shown;
    }

    private void OnMapInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { Pressed: true } click) return;
        if (click.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) Zoom(click.ButtonIndex == MouseButton.WheelUp ? 0.5 : 2);
        else if (click.ButtonIndex == MouseButton.Left) Clicked(click.Position);
        _map.AcceptEvent();
    }

    private void Clicked(Vector2 at)
    {
        var near = _book.All.Select(w => (w.Id, At: OnScreen(w.X, w.Z)))
            .Concat(_places.Select(p => (p.Id, At: OnScreen(p.X, p.Z))))
            .Where(p => p.At.DistanceTo(at) <= Near)
            .OrderBy(p => p.At.DistanceSquaredTo(at))
            .Select(p => p.Id).FirstOrDefault();
        if (near is not null)
        {
            Select(near);
            return;
        }
        var shown = _map.Size.X / Pixels;
        var x = _center.X + (at.X / shown - Pixels / 2) * _zoom;
        var z = _center.Z + (at.Y / shown - Pixels / 2) * _zoom;
        // La hauteur vue à cet endroit ; jamais vu : le niveau de la mer.
        var y = _world.HeightAt((int)Math.Floor(x), (int)Math.Floor(z)) ?? WorldConst.SeaLevel;
        StartNew(new Vector3((float)x, y, (float)z));
    }

    public void Select(string id)
    {
        _selected = id;
        _form = null;
        _confirming = false;
        Rebuild();
        Changed?.Invoke();
    }

    // ----- La liste et ses boutons -----

    private IEnumerable<MapMark> KnownPlaces() =>
        _places.OrderBy(p => Compass.Distance(p.X - _player.X, p.Z - _player.Z));

    private string Signature() => $"{_book.Version}|{_selected}|{CanShare()}|" +
        string.Join(',', _places.Select(p => p.Id).Order(StringComparer.Ordinal));

    private string RowText(string id, string name, double x, double z) =>
        $"{(_book.Target?.Id == id ? "> " : "")}{name} · {Compass.Distance(x - _player.X, z - _player.Z)} m";

    private void Distances()
    {
        foreach (var w in _book.All)
            if (_rows.TryGetValue(w.Id, out var row)) row.Text = RowText(w.Id, w.Name, w.X, w.Z);
        foreach (var p in _places)
            if (_rows.TryGetValue(p.Id, out var row)) row.Text = RowText(p.Id, p.Name, p.X, p.Z);
    }

    private static void Empty(Container box)
    {
        foreach (var child in box.GetChildren())
        {
            box.RemoveChild(child);
            child.QueueFree();
        }
    }

    private void Rebuild(string? proposed = null)
    {
        _listed = Signature();
        // La saisie en cours ne doit pas être effacée.
        var typed = proposed ?? _name?.Text;
        _name = null;
        Empty(_list);
        Empty(_actions);
        _rows.Clear();

        Heading("Mes repères");
        if (_book.All.Count == 0) Heading("Aucun : clique sur la carte.");
        foreach (var w in _book.All) Row(w.Id, w.Name, w.X, w.Z, Color(w.Color), w.From);
        if (_places.Count > 0) Heading("Lieux connus");
        foreach (var p in KnownPlaces()) Row(p.Id, p.Name, p.X, p.Z, p.Color, "");

        if (_form is { } form) Form(form, typed ?? "");
        else if (_selected is { } id) Chosen(id);
    }

    private void Heading(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", Theming.Turquoise);
        _list.AddChild(label);
    }

    private void Row(string id, string name, double x, double z, Color color, string from)
    {
        var image = Image.CreateEmpty(12, 12, false, Image.Format.Rgba8);
        image.Fill(new Color("12091a"));
        image.FillRect(new Rect2I(2, 2, 8, 8), color);
        var row = new Button
        {
            Name = "Repere", Text = RowText(id, name, x, z), Icon = ImageTexture.CreateFromImage(image),
            Alignment = HorizontalAlignment.Left, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, FocusMode = Control.FocusModeEnum.None,
            ToggleMode = true, ButtonPressed = id == _selected, TooltipText = from.Length > 0 ? $"{name} (de {from})" : name,
        };
        if (_book.Target?.Id == id)
            foreach (var state in (string[])["font_color", "font_pressed_color", "font_hover_color"])
                row.AddThemeColorOverride(state, Theming.Gold);
        row.Pressed += () => Select(id);
        _list.AddChild(row);
        _rows[id] = row;
    }

    private static Button Press(string text, Action done, bool enabled = true)
    {
        var button = new Button
        {
            Text = text, Disabled = !enabled, FocusMode = Control.FocusModeEnum.None,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        button.Pressed += done;
        return button;
    }

    private void Line(params Control[] controls)
    {
        var line = new HBoxContainer();
        foreach (var control in controls) line.AddChild(control);
        _actions.AddChild(line);
    }

    private void Chosen(string id)
    {
        var own = _book.All.FirstOrDefault(w => w.Id == id);
        var place = _places.FirstOrDefault(p => p.Id == id);
        if (own is null && place is null) return;
        if (_confirming && own is not null)
        {
            _actions.AddChild(new Label
            {
                Text = $"Supprimer « {own.Name} » ?", AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(Side, 0),
            });
            Line(Press("Supprimer", () =>
            {
                _book.Remove(id);
                _selected = null;
                _confirming = false;
                Rebuild();
                Changed?.Invoke();
            }), Press("Garder", () => { _confirming = false; Rebuild(); }));
            return;
        }
        var tracked = _book.Target?.Id == id;
        _actions.AddChild(Press(tracked ? "Ne plus suivre" : "Suivre", () =>
        {
            _book.Track(tracked ? null : own ?? PlaceAsTarget(place!));
            Rebuild();
            Changed?.Invoke();
        }));
        if (own is null) return;
        Line(Press("Renommer", () =>
        {
            _form = (id, new Vector3((float)own.X, (float)own.Y, (float)own.Z), own.Color);
            Rebuild(own.Name);
        }), Press("Supprimer", () => { _confirming = true; Rebuild(); }));
        var share = Press("Partager", () =>
        {
            Share?.Invoke(own);
            _status.Text = $"« {own.Name} » envoyé à tes amis.";
        }, CanShare());
        if (!CanShare()) share.TooltipText = "Quand des amis sont dans la partie";
        _actions.AddChild(share);
    }

    private Waypoint PlaceAsTarget(MapMark place) =>
        new(place.Id, place.Name, place.X, _world.HeightAt((int)place.X, (int)place.Z) ?? WorldConst.SeaLevel, place.Z, 4);

    private void Form((string? Id, Vector3 At, int Color) form, string text)
    {
        _actions.AddChild(new Label { Text = form.Id is null ? "Nouveau repère" : "Renommer" });
        _name = new LineEdit { Text = text, MaxLength = WaypointBook.NameLength, PlaceholderText = "Son nom" };
        _name.TextSubmitted += _ => Confirm();
        _actions.AddChild(_name);
        var swatches = new HBoxContainer();
        swatches.AddThemeConstantOverride("separation", 4);
        for (var i = 0; i < WaypointBook.Colors.Count; i++)
        {
            var color = i;
            var swatch = new Button
            {
                Name = $"Couleur{i}", CustomMinimumSize = new Vector2(32, 30), FocusMode = Control.FocusModeEnum.None,
            };
            var box = Theming.Slot(i == form.Color ? Colors.White : new Color("12091a"), Color(i), 2);
            foreach (var state in (string[])["normal", "hover", "pressed"]) swatch.AddThemeStyleboxOverride(state, box);
            swatch.Pressed += () =>
            {
                _form = (form.Id, form.At, color);
                Rebuild();
                Changed?.Invoke();
            };
            swatches.AddChild(swatch);
        }
        _actions.AddChild(swatches);
        Line(Press("Valider", Confirm), Press("Annuler", Cancel));
        var line = _name;
        Callable.From(() =>
        {
            if (!IsInstanceValid(line) || !line.IsInsideTree()) return;
            line.GrabFocus();
            line.SelectAll();
        }).CallDeferred();
    }

    private void Confirm()
    {
        if (_form is not { } form || _name is null) return;
        if (form.Id is { } id) _book.Edit(id, _name.Text, form.Color);
        else
        {
            var added = _book.Add(_name.Text, form.At.X, form.At.Y, form.At.Z, form.Color);
            _selected = added?.Id;
        }
        EndForm();
    }

    private void Cancel() => EndForm();

    private void EndForm()
    {
        var close = _closeAfter;
        _form = null;
        _name = null;
        _closeAfter = false;
        if (close)
        {
            Close();
            return;
        }
        Rebuild();
        Changed?.Invoke();
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || Blocked() || e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
        GetViewport().SetInputAsHandled();
        if (_form is not null) Cancel();
        else if (_confirming)
        {
            _confirming = false;
            Rebuild();
        }
        else Close();
    }
}
