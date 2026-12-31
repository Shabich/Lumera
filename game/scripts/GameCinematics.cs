using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// Les cinématiques : arrivée dans un nouveau monde, lien avec une monture, premier sanctuaire.
/// Pendant une scène le joueur ne bouge pas et ne risque rien ; le monde, lui, continue (on ne bloque pas les amis).
/// Hors scène, il n'y a aucun nœud et seulement une vérification de distance deux fois par seconde.
/// </summary>
public sealed partial class Game
{
    private CinematicPlayback? _scene;
    private SeenCinematics? _seen;
    /// <summary>Faux pendant les essais et les captures automatiques.</summary>
    private bool _scenesAllowed;
    private bool _newArrival;
    private double _sinceDiscovery, _sceneWait;
    private CanvasLayer? _sceneLayer;
    private ColorRect _sceneBlack = null!, _sceneTop = null!, _sceneBottom = null!, _sceneFlash = null!;
    private Label _sceneText = null!, _sceneHint = null!;
    private string _sceneSubject = "";
    private Action? _sceneEnd;
    private Vector3 _sceneCenter;
    private float _sceneSize, _sceneYaw, _sceneReach;
    private bool _sceneStarted, _sceneFlashed, _hudBefore;
    private CreatureView? _sceneVeilleur;

    private bool InScene => _scene is not null;

    private void StartCinematics(bool newArrival)
    {
        _scenesAllowed = AutoCapture.Parse(OS.GetCmdlineUserArgs()) is null;
        _newArrival = newArrival;
        _seen = new SeenCinematics(_world.Storage is { } s ? System.IO.Path.Combine(s.Folder, "cinematiques.json") : null);
    }

    /// <summary>L'option --cinematique=nom : joue la scène demandée, même pendant une capture. Pour le sanctuaire, ajouter --sanctuaire=40 (terrain déjà chargé).</summary>
    public void TestCinematic(string name)
    {
        if (Cinematics.Named(name) is not { } kind)
        {
            GD.PushError($"Cinématique inconnue : {name}");
            return;
        }
        switch (kind)
        {
            case Cinematic.Arrivee:
                Play(kind);
                break;
            case Cinematic.Lien:
                if (_body.Mount is null) TestCompanion(Species.FeeDragon, true);
                _body.Flying = true;
                Play(kind, "Sylphe");
                break;
            default:
                var spawn = _world.Generator.FindSpawn();
                if (_world.Generator.NearestShrine(spawn.X, spawn.Z, God.Dorrun) is not { } shrine) return;
                GoToShrine(40);
                PlayShrine(shrine);
                break;
        }
    }

    private void PlayShrine(Shrine shrine)
    {
        var deity = Gods.Of(shrine.God);
        var giant = shrine.God == God.Dorrun;
        _sceneCenter = new Vector3(shrine.X + 0.5f, shrine.Ground + (giant ? 34 : 8), shrine.Z + 0.5f);
        // On part du côté d'où l'on arrive.
        _sceneYaw = (float)Math.Atan2(_body.X - _sceneCenter.X, _body.Z - _sceneCenter.Z);
        _sceneSize = giant ? 80 : 42;
        Play(Cinematic.Sanctuaire, $"Sanctuaire de {deity.Name}, {deity.Title}");
    }

    private void Play(Cinematic kind, string subject = "", Action? end = null)
    {
        if (_scene is not null) return;
        _scene = new CinematicPlayback(kind);
        (_sceneSubject, _sceneEnd, _sceneStarted, _sceneFlashed, _sceneWait) = (subject, end, false, false, 0);
        StopMining();
        LowerArms();
        _knock.Stop();
        _hands.StopEating();
        _body.VelocityY = 0;
        _hudBefore = _hud.Visible;
        _hud.Visible = false;

        _sceneLayer = new CanvasLayer { Layer = 5 };
        ColorRect Veil(Color color)
        {
            var veil = new ColorRect { Color = color, MouseFilter = Godot.Control.MouseFilterEnum.Ignore };
            _sceneLayer.AddChild(veil);
            return veil;
        }
        Label Text(int size, Color color)
        {
            var label = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Godot.Control.MouseFilterEnum.Ignore,
            };
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", color);
            label.AddThemeColorOverride("font_outline_color", new Color("05060f"));
            label.AddThemeConstantOverride("outline_size", 6);
            _sceneLayer.AddChild(label);
            return label;
        }
        _sceneFlash = Veil(new Color(0.85f, 1, 0.97f, 0));
        _sceneBlack = Veil(new Color(0, 0, 0, 0));
        _sceneTop = Veil(Colors.Black);
        _sceneBottom = Veil(Colors.Black);
        _sceneText = Text(24, UiStyleCream);
        _sceneHint = Text(14, new Color(1, 1, 1, 0.55f));
        _sceneHint.Text = "Échap ou Espace : passer";
        AddChild(_sceneLayer);
        DrawScene();
    }

    private static readonly Color UiStyleCream = new("fff1c2");

    private void EndScene()
    {
        var end = _sceneEnd;
        _scene = null;
        _sceneEnd = null;
        _sceneLayer?.QueueFree();
        _sceneLayer = null;
        _sceneVeilleur?.QueueFree();
        _sceneVeilleur = null;
        _hud.Visible = _hudBefore;
        end?.Invoke();
    }

    /// <summary>Échap ou Espace passe la scène ; les autres touches et la souris attendent sa fin.</summary>
    public override void _Input(InputEvent e)
    {
        if (_scene is not { } scene || e is InputEventKey { Keycode: Key.F11 }) return;
        if (e is not (InputEventKey or InputEventMouseButton or InputEventMouseMotion)) return;
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.Space }) scene.Skip();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Déclenche les scènes, puis fait avancer celle qui joue. Appelé après la caméra du jeu.</summary>
    private void UpdateCinematic(double delta)
    {
        if (_scene is null)
        {
            if (_scenesAllowed && !Paused && !_hud.PanelOpen && !Writing && !MapOpen && _bed is null) Discover(delta);
            return;
        }
        var scene = _scene;
        // Le monde pas encore affiché : on patiente sur le noir (pas plus de vingt secondes).
        if (!_sceneStarted)
        {
            _sceneWait += delta;
            if (scene.Kind == Cinematic.Arrivee && !scene.Leaving && !WorldReady && _sceneWait < 20) return;
            _sceneStarted = true;
            SetUpScene();
        }
        scene.Advance(delta);
        if (scene.Done)
        {
            EndScene();
            return;
        }
        if (!scene.GameView) FilmScene(scene);
        else if (_sceneVeilleur is not null) _sceneVeilleur.Visible = false;
        DrawScene();
    }

    private void Discover(double delta)
    {
        if (_newArrival && _seen is not null)
        {
            _newArrival = false;
            if (_seen.Claim(Cinematic.Arrivee)) Play(Cinematic.Arrivee);
            return;
        }
        if ((_sinceDiscovery += delta) < 0.5) return;
        _sinceDiscovery = 0;
        if (_seen is null || _seen.Has(Cinematic.Sanctuaire) || _ride is not null || _trial is not null || _ships.Aboard is not null) return;
        foreach (var s in _beacons.Known)
        {
            double dx = s.X - _body.X, dz = s.Z - _body.Z;
            if (dx * dx + dz * dz > Cinematics.Discovery * Cinematics.Discovery || Math.Abs(s.Ground - _body.Y) > 50) continue;
            if (_seen.Claim(Cinematic.Sanctuaire)) PlayShrine(s);
            return;
        }
    }

    /// <summary>Le lien vient de se faire : la scène, puis l'annonce (l'affichage est caché pendant la scène).</summary>
    private void CelebrateBond(string name, Action announce)
    {
        if (_scenesAllowed && _seen is not null && _scene is null && _seen.Claim(Cinematic.Lien)) Play(Cinematic.Lien, name, announce);
        else announce();
    }

    private void SetUpScene()
    {
        switch (_scene!.Kind)
        {
            case Cinematic.Arrivee:
                // On choisit le côté le moins boisé pour descendre.
                _yaw = Enumerable.Range(0, 8).Select(i => _yaw + i * Mathf.Pi / 4).MinBy(Obstacles);
                _pitch = -0.08f;
                _sceneVeilleur = new CreatureView(Species.Veilleur, variant: _look, worn: _worn.Code)
                {
                    Position = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z),
                };
                AddChild(_sceneVeilleur);
                break;
            case Cinematic.Lien:
                _behind = true;
                var mount = _body.Mount;
                _sceneSize = Colossi.Tramples(mount) ? 20 : Saddles.Flies(mount) ? 12 : 8;
                // Derrière le cavalier au départ.
                _sceneYaw = _yaw;
                _sceneReach = _sceneSize;
                break;
        }
    }

    /// <summary>Combien de blocs gênent la descente si elle vient de ce côté.</summary>
    private int Obstacles(float yaw)
    {
        var eye = new Vector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        var count = 0;
        for (var time = 2.0; time < 13; time += 0.25)
        {
            var at = eye + Offset(Cinematics.Camera(Cinematic.Arrivee, time), yaw);
            if (_world.PeekAt(at.X, at.Y, at.Z) is { } b && b != Block.Air) count++;
        }
        return count;
    }

    private static Vector3 Offset(CameraShot shot, float yaw) =>
        new Basis(Vector3.Up, yaw + shot.Angle) * new Vector3(0, shot.Height, shot.Distance);

    private void FilmScene(CinematicPlayback scene)
    {
        var eye = new Vector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        switch (scene.Kind)
        {
            case Cinematic.Arrivee:
            {
                var shot = Cinematics.Camera(scene.Kind, scene.Time);
                var at = eye + Offset(shot, _yaw);
                // De loin, on regarde le veilleur ; en arrivant, le regard se relève vers l'horizon.
                var ahead = eye - new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z * 12;
                var near = Cinematics.Smooth(1 - shot.Distance / 12);
                _camera.Position = at;
                _camera.LookAt((eye - new Vector3(0, 0.6f, 0)).Lerp(ahead, near));
                if (_sceneVeilleur is not null)
                {
                    _sceneVeilleur.Visible = at.DistanceTo(eye) > 2.5f;
                    _sceneVeilleur.Rotation = new Vector3(0, _yaw, 0);
                    _sceneVeilleur.Animate(Anim.Repos, GetProcessDeltaTime());
                }
                break;
            }
            case Cinematic.Lien:
            {
                var seat = Seat(eye);
                var shot = Cinematics.Camera(scene.Kind, scene.Time, _sceneSize);
                var from = seat + new Vector3(0, 0.6f, 0);
                var way = Offset(shot, _sceneYaw);
                // La caméra se rapproche, en douceur, quand un bloc la gêne.
                var free = 2f;
                while (free < way.Length())
                {
                    var probe = from + way.Normalized() * (free + 0.4f);
                    if (_world.PeekAt(probe.X, probe.Y, probe.Z) is { } b && Blocks.IsSolid(b)) break;
                    free += 0.3f;
                }
                _sceneReach = Mathf.Lerp(_sceneReach, free, (float)Math.Min(1, GetProcessDeltaTime() * 5));
                _camera.Position = from + way.Normalized() * Math.Min(_sceneReach, way.Length());
                _camera.LookAt(from);
                if (!_sceneFlashed && scene.Time >= Cinematics.FlashAt(scene.Kind))
                {
                    _sceneFlashed = true;
                    _merge.Play(seat);
                    _sounds.Play(Sound.Carillon);
                }
                break;
            }
            default:
            {
                var at = _sceneCenter + Offset(Cinematics.Camera(scene.Kind, scene.Time, _sceneSize), _sceneYaw);
                // Jamais dans la colline.
                at.Y = Math.Max(at.Y, _world.Generator.HeightAt((int)Math.Floor(at.X), (int)Math.Floor(at.Z)) + 9);
                _camera.Position = at;
                _camera.LookAt(_sceneCenter);
                break;
            }
        }
    }

    private void DrawScene()
    {
        if (_scene is not { } scene) return;
        var screen = GetViewport().GetVisibleRect().Size;
        var bar = screen.Y * 0.11f;
        var shown = bar * (float)scene.Bars;
        _sceneBlack.Size = _sceneFlash.Size = screen;
        _sceneBlack.Color = new Color(0, 0, 0, _sceneStarted ? (float)scene.Black : 1);
        _sceneFlash.Color = _sceneFlash.Color with { A = (float)scene.Flash * 0.75f };
        _sceneTop.Size = _sceneBottom.Size = new Vector2(screen.X, shown);
        _sceneBottom.Position = new Vector2(0, screen.Y - shown);
        var (text, opacity) = scene.Line(_sceneSubject);
        _sceneText.Text = text;
        _sceneText.Modulate = new Color(1, 1, 1, (float)opacity);
        _sceneText.Position = new Vector2(0, screen.Y - bar * 2.1f);
        _sceneText.Size = new Vector2(screen.X, bar);
        _sceneHint.Modulate = new Color(1, 1, 1, (float)scene.Bars);
        _sceneHint.Position = new Vector2(0, screen.Y - bar * 0.75f);
        _sceneHint.Size = new Vector2(screen.X - 24, bar * 0.5f);
        _sceneHint.HorizontalAlignment = HorizontalAlignment.Right;
    }
}
