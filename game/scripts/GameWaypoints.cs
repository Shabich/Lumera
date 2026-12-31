using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>La carte et ses repères : ce qu'on suit, la minicarte, la colonne de lumière et le partage.</summary>
public sealed partial class Game
{
    private WaypointBook _waypoints = WaypointBook.Load(null);
    private readonly WaypointBeam _waypointBeam = new();
    private Color _targetColor = Colors.White;
    private readonly MapScreen _mapScreen = new() { Name = "Carte" };

    private void StartWaypoints()
    {
        _waypoints = WaypointBook.Load(_world.Storage is { } s ? System.IO.Path.Combine(s.Folder, "reperes.json") : null);
        AddChild(_waypointBeam);
        AddChild(_mapScreen);
        _mapScreen.Bind(_waypoints);
        _hud.Map = _mapScreen;
        _mapScreen.Changed = () => _sinceMap = 1;
        _mapScreen.Blocked = () => Paused;
        _mapScreen.CanShare = () => Session is { Others.Count: > 0 };
        _mapScreen.Share = w => Session?.ShareWaypoint(w);
        _mapScreen.Closed = () =>
        {
            _sinceMap = 1;
            if (!Paused && !_hud.PanelOpen) Pointer.Mode = Input.MouseModeEnum.Captured;
        };
    }

    private void ReceiveWaypoint(string from, Waypoint shared)
    {
        _hud.Announce(_waypoints.Receive(shared, from) is null
            ? $"{from} t'envoie un repère, mais ton carnet est plein."
            : $"{from} t'a partagé le repère « {shared.Name} » (carte : {MapKeyName}).");
        _sinceMap = 1;
    }

    private string MapKeyName => Keys[Act.Map] == (long)Key.M ? "M"
        : OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical((Key)Keys[Act.Map]));

    /// <summary>Les lieux de la carte : le lit, ce qu'on a découvert et les amis.</summary>
    private IEnumerable<MapMark> Marks()
    {
        if (_home is { } home) yield return new("lit", "Ton lit", home.X + 0.5, home.Z + 0.5, new Color("f2c46d"));
        foreach (var village in VillageMarks()) yield return village;
        foreach (var ship in ShipMarks()) yield return ship;
        foreach (var secret in SecretMarks()) yield return secret;
        foreach (var shrine in ShrineMarks()) yield return shrine;
        foreach (var lair in _world.Generator.Lairs)
            yield return new($"antre:{lair.Boss}", $"Antre : {lair.Name}", lair.X + 0.5, lair.Z + 0.5, new Color("ff5d8f"));
        foreach (var mark in LegendMarks()) yield return mark;
        foreach (var mark in GiantMarks()) yield return mark;
        if (Session is null) yield break;
        foreach (var (id, other) in Session.Others)
            yield return new(WaypointBook.Friend + id, other.Name, other.X, other.Z, new Color("38e8d0"));
    }

    private void DrawMaps(double delta)
    {
        var target = _waypoints.Target;
        _waypointBeam.Show(_waypoints.Beam ? target : null, _targetColor, _camera.Position);
        _sinceMap += delta;
        if (_sinceMap < 0.2) return;
        _sinceMap = 0;
        var places = Marks().ToList();
        // Un lieu garde sa couleur de la carte ; un repère, la sienne.
        if (target is not null)
            _targetColor = places.FirstOrDefault(p => p.Id == target.Id)?.Color ?? MapScreen.Color(target.Color);
        // Un navire ou un ami se déplace : la boussole le suit.
        if (target is not null && places.FirstOrDefault(p => p.Id == target.Id) is { } live) _waypoints.Move(live.X, live.Z);
        var player = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        _hud.DrawMaps(_map, player, _yaw, places, _waypoints);
        _mapScreen.Draw(_map, player, _yaw, places);
    }

    public bool MapOpen => _mapScreen.IsOpen;

    public void ToggleMap()
    {
        if (_mapScreen.IsOpen)
        {
            _mapScreen.Close();
            return;
        }
        _mapScreen.Open();
        _sinceMap = 1;
        Pointer.Mode = Input.MouseModeEnum.Visible;
    }

    /// <summary>La touche « poser un repère » : à l'endroit où l'on est, il ne reste qu'à valider son nom.</summary>
    private void MarkHere()
    {
        var closeAfter = !_mapScreen.IsOpen;
        if (closeAfter) ToggleMap();
        _mapScreen.StartNew(new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z), closeAfter);
    }

    public bool Minimap { set => _hud.MinimapVisible = value; }

    /// <summary>Test : des repères d'exemple autour du joueur, le plus lointain suivi ; la carte ouverte si demandé.</summary>
    public void TestWaypoints(int mode)
    {
        foreach (var w in _waypoints.All.ToArray()) _waypoints.Remove(w.Id);
        _waypoints.ShowBeam(true);
        var far = _waypoints.Add("Grande mine", _body.X + 140, _body.Y, _body.Z - 260, 1)!;
        var near = _waypoints.Add("Ma cabane", _body.X - 30, _body.Y, _body.Z + 20, 3)!;
        _waypoints.Add("Plage aux coquillages", _body.X + 60, _body.Y, _body.Z + 45, 5);
        _waypoints.Track(mode == 3 ? near : far);
        if (mode == 2)
        {
            ToggleMap();
            _mapScreen.Select(far.Id);
        }
        else if (mode == 4) MarkHere();
        else
        {
            // Face au repère suivi, pour voir sa colonne.
            var t = _waypoints.Target!;
            _yaw = Mathf.Atan2(-(float)(t.X - _body.X), -(float)(t.Z - _body.Z));
            _pitch = 0.1f;
        }
    }
}
