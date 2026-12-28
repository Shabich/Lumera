using Godot;
using Lumera.Core;
using Lumera.Core.Net;
using NVector3 = System.Numerics.Vector3;

namespace Lumera.Game;

/// <summary>Une partie en cours : joueur, caméra, ciel, casser et poser, sauvegarde.</summary>
public sealed partial class Game : Node3D
{
    public static readonly Block[] Hotbar =
        [Block.Herbe, Block.Terre, Block.Pierre, Block.Ardoise, Block.Sable, Block.Tronc, Block.Planches, Block.Feuillage, Block.Lanterne];

    private const float Reach = 6;
    private const double DayLength = 1200; // secondes pour un jour complet

    private readonly World _world;
    private readonly BlockMaterials _materials;
    private readonly PlayerBody _body = new();
    private readonly Camera3D _camera = new() { Fov = 75, Far = 1500 };
    private readonly Godot.Environment _environment = new() { BackgroundMode = Godot.Environment.BGMode.Color };
    private readonly MeshInstance3D _outline;
    private WorldView _view = null!;
    private Hud _hud = null!;
    private float _yaw, _pitch = -0.1f;
    private double _sinceSave, _actionCooldown;
    private int _slot;

    private readonly Dictionary<int, Node3D> _avatars = [];
    private double _sinceMove;
    private readonly DreamMerge _merge = new();
    public int Merged { get; private set; }

    public bool Paused { get; set; }
    public Session? Session { get; private set; }
    /// <summary>Position d'arrivée imposée (invité : près de l'hôte).</summary>
    public Vector3? Arrival { get; init; }
    /// <summary>Heure du jour de 0 à 1 (0,25 = matin, 0,75 = soir).</summary>
    public double Time { get; set; } = 0.3;
    public int Radius { get => _view.Radius; set => _view.Radius = value; }
    public bool WorldReady => _view.IsIdle;
    public int SectionCount => _view.SectionCount;
    public World World => _world;

    public Game(World world, BlockMaterials materials, int radius)
    {
        _world = world;
        _materials = materials;
        _view = new WorldView(world, materials, radius);
        _outline = BuildOutline();
    }

    public override void _Ready()
    {
        _hud = new Hud(_materials);
        AddChild(_view);
        AddChild(_merge);
        AddChild(_camera);
        AddChild(_outline);
        AddChild(_hud);
        AddChild(new WorldEnvironment { Environment = _environment });
        _camera.Current = true;

        if (Arrival is { } arrival)
        {
            (_body.X, _body.Y, _body.Z) = (arrival.X, arrival.Y, arrival.Z);
        }
        else if (_world.Storage?.LoadPlayer() is { } saved)
        {
            (_body.X, _body.Y, _body.Z) = (saved.X, saved.Y, saved.Z);
            (_yaw, _pitch) = (saved.Yaw, saved.Pitch);
        }
        else
        {
            var spawn = _world.Generator.FindSpawn();
            (_body.X, _body.Y, _body.Z) = (spawn.X + 0.5, spawn.Y + 1, spawn.Z + 0.5);
        }
        _hud.Select(_slot);
    }

    public void Join(Session session)
    {
        Session = session;
        session.BlockChanged += p => _view.Refresh(p);
        session.ChunkReplaced += OnMerged;
        session.Notice += text => _hud.Announce(text);
    }

    private void OnMerged(ChunkPos pos)
    {
        Merged++;
        _view.Reload(pos);
        // Un chunk ne change pas sous un joueur sans le replacer en lieu sûr.
        if (ChunkPos.Of((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z)) == pos)
            _body.MoveToSafety(_world.Peek, _body.OnGround);
        int x = pos.X * 16 + 8, z = pos.Z * 16 + 8;
        _merge.Play(new Vector3(x, _world.Generator.HeightAt(x, z) + 6, z));
    }

    private void UpdateSession(double delta)
    {
        if (Session is null) return;
        _sinceMove += delta;
        if (_sinceMove >= 1.0 / 15)
        {
            _sinceMove = 0;
            Session.LocalMove(_body.X, _body.Y, _body.Z, _yaw);
        }
        Session.Poll(Time);
        if (Session is ClientSession { HostTime: { } hostTime } client)
        {
            Time = hostTime;
            client.HostTime = null;
        }

        foreach (var id in _avatars.Keys.Where(id => !Session.Others.ContainsKey(id)).ToArray())
        {
            _avatars[id].QueueFree();
            _avatars.Remove(id);
        }
        foreach (var (id, other) in Session.Others)
        {
            var target = new Vector3((float)other.X, (float)other.Y, (float)other.Z);
            if (!_avatars.TryGetValue(id, out var avatar))
            {
                _avatars[id] = avatar = Avatar.Build(id, other.Name);
                avatar.Position = target;
                AddChild(avatar);
            }
            // Lisse le mouvement entre deux messages.
            avatar.Position = avatar.Position.Lerp(target, (float)Math.Min(1, delta * 12));
            avatar.Rotation = new Vector3(0, other.Yaw, 0);
        }
    }

    /// <summary>Utilisé par les captures d'écran automatiques.</summary>
    public void Look(float yaw, float pitch, double? height = null)
    {
        (_yaw, _pitch) = (yaw, pitch);
        if (height is null) return;
        _body.Flying = true;
        _body.Y = height.Value;
    }

    /// <summary>Test : recule le joueur, pour voir celui qui est arrivé au même endroit.</summary>
    public void StepBack(double blocks) => (_body.X, _body.Z) = (_body.X + blocks / 2, _body.Z + blocks);

    /// <summary>Test : joue l'effet de fusion devant le joueur.</summary>
    public void ShowMergeEffect() => _merge.Play(new Vector3(
        (float)(_body.X - Math.Sin(_yaw) * 14), (float)_body.Y + 1, (float)(_body.Z - Math.Cos(_yaw) * 14)));

    /// <summary>Test : bâtit une petite colonne devant le joueur puis sauvegarde.</summary>
    public void BuildTestPillar()
    {
        int x = (int)Math.Floor(_body.X - Math.Sin(_yaw) * 5), z = (int)Math.Floor(_body.Z - Math.Cos(_yaw) * 5);
        var ground = _world.Generator.HeightAt(x, z);
        for (var i = 1; i <= 4; i++)
        {
            var p = new BlockPos(x, ground + i, z);
            if (_world.GetBlock(p) == Block.HerbeLueur) _world.Break(p);
            _world.Place(p, Block.Lanterne);
            Session?.LocalEdit(p, Block.Lanterne);
            _view.Refresh(p);
        }
        Save();
    }

    public override void _Process(double delta)
    {
        Time = (Time + delta / DayLength) % 1;
        var p = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        _view.Update(p);
        if (!Paused) Control(delta);
        UpdateSession(delta);

        _camera.Position = new Vector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        _camera.Rotation = new Vector3(_pitch, _yaw, 0);
        UpdateSky();

        var hit = Target();
        _outline.Visible = hit is not null && !Paused;
        if (hit is { } h) _outline.Position = new Vector3(h.Block.X, h.Block.Y, h.Block.Z);

        _sinceSave += delta;
        if (_sinceSave > 30) Save();

        _hud.SetDebug($"{Engine.GetFramesPerSecond()} images/s   x {_body.X:F0}  y {_body.Y:F0}  z {_body.Z:F0}" +
                      $"   sections {_view.SectionCount}{(_body.Flying ? "   (vol)" : "")}");
    }

    private void Control(double delta)
    {
        static float Axis(Key negative, Key positive) =>
            (Input.IsPhysicalKeyPressed(positive) ? 1 : 0) - (Input.IsPhysicalKeyPressed(negative) ? 1 : 0);

        // Touches lues par leur position : ZQSD sur un clavier français, WASD ailleurs.
        var side = Axis(Key.A, Key.D);
        var forward = Axis(Key.S, Key.W);
        var sin = MathF.Sin(_yaw);
        var cos = MathF.Cos(_yaw);
        _body.Step(_world.Peek, new MoveInput(
            cos * side - sin * forward,
            -sin * side - cos * forward,
            Input.IsPhysicalKeyPressed(Key.Space),
            Input.IsPhysicalKeyPressed(Key.Shift),
            Input.IsPhysicalKeyPressed(Key.C)), delta);

        _actionCooldown -= delta;
        if (_actionCooldown > 0 || Input.MouseMode != Input.MouseModeEnum.Captured) return;
        if (Input.IsMouseButtonPressed(MouseButton.Left)) Act(place: false);
        else if (Input.IsMouseButtonPressed(MouseButton.Right)) Act(place: true);
    }

    private RayHit? Target()
    {
        var eye = new NVector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        var d = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        return Raycast.Cast(_world.Peek, eye, new NVector3(d.X, d.Y, d.Z), Reach);
    }

    private void Act(bool place)
    {
        if (Target() is not { } hit) return;
        var pos = place ? hit.Previous : hit.Block;
        if (place && _body.Overlaps(pos)) return;
        if (place ? _world.Place(pos, Hotbar[_slot]) : _world.Break(pos))
        {
            Session?.LocalEdit(pos, place ? Hotbar[_slot] : Block.Air);
            _view.Refresh(pos);
            _actionCooldown = 0.22;
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Paused) return;
        if (e is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            _yaw -= motion.Relative.X * 0.0025f;
            _pitch = Math.Clamp(_pitch - motion.Relative.Y * 0.0025f, -1.55f, 1.55f);
        }
        else if (e is InputEventMouseButton { Pressed: true } button)
        {
            if (button.ButtonIndex == MouseButton.WheelUp) Select(_slot - 1);
            else if (button.ButtonIndex == MouseButton.WheelDown) Select(_slot + 1);
            else _actionCooldown = 0;
        }
        else if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            var code = key.PhysicalKeycode;
            if (code is >= Key.Key1 and <= Key.Key9) Select((int)(code - Key.Key1));
            else if (code == Key.F) _body.Flying = !_body.Flying;
            else if (code == Key.F3) _hud.ToggleDebug();
        }
    }

    private void Select(int slot)
    {
        _slot = (slot + Hotbar.Length) % Hotbar.Length;
        _hud.Select(_slot);
    }

    private void UpdateSky()
    {
        // 0 = nuit noire, 1 = plein jour.
        var sun = Math.Sin((Time - 0.25) * Math.Tau);
        var day = (float)Math.Clamp(sun * 3 + 0.5, 0, 1);
        var sky = new Color("151a3d").Lerp(new Color("8fc9ee"), day);
        var dusk = (float)Math.Clamp(1 - Math.Abs(sun) * 4, 0, 1);
        sky = sky.Lerp(new Color("d98aa6"), dusk * 0.6f);
        _environment.BackgroundColor = sky;

        var far = _view.Radius * 16f;
        _materials.Set("lumiere", new Color("3d4680").Lerp(new Color("ffffff"), day));
        _materials.Set("brume", sky);
        _materials.Set("nuit", 1 - day);
        _materials.Set("brume_debut", far * 0.6f);
        _materials.Set("brume_fin", far * 0.95f);
    }

    private static MeshInstance3D BuildOutline()
    {
        var mesh = new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines, new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color("38e8d0"),
        });
        const float a = -0.005f, b = 1.005f;
        float[] ends = [a, b];
        foreach (var u in ends)
        foreach (var v in ends)
        {
            mesh.SurfaceAddVertex(new Vector3(a, u, v)); mesh.SurfaceAddVertex(new Vector3(b, u, v));
            mesh.SurfaceAddVertex(new Vector3(u, a, v)); mesh.SurfaceAddVertex(new Vector3(u, b, v));
            mesh.SurfaceAddVertex(new Vector3(u, v, a)); mesh.SurfaceAddVertex(new Vector3(u, v, b));
        }
        mesh.SurfaceEnd();
        return new MeshInstance3D { Mesh = mesh, Visible = false };
    }

    public override void _ExitTree() => Session?.Dispose();

    public void Save()
    {
        _sinceSave = 0;
        try
        {
            _world.Save();
            _world.Storage?.SavePlayer(new PlayerState(_body.X, _body.Y, _body.Z, _yaw, _pitch));
        }
        catch (IOException e)
        {
            GD.PushError($"Sauvegarde impossible : {e.Message}");
        }
    }
}
