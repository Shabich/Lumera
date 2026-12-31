using Godot;
using Lumera.Core;
using NVector3 = System.Numerics.Vector3;

namespace Lumera.Game;

/// <summary>
/// Les essais automatiques (--essais=1, ou --essais=seau,peche) : le jeu s'essaie tout seul, avec de vrais
/// clics et de vraies touches, et vérifie ce qui en résulte. Le décor est posé de force ; les gestes, jamais.
/// Chaque essai écrit « ESSAI OK » ou « ESSAI KO » ; les captures vont à côté de --capture.
/// Exemple : godot --path game -- --essais=1 --capture=/dossier/es2-.png --world=essai-jeu --seed=1
/// </summary>
public sealed partial class Game
{
    // Une petite plate-forme en plein ciel : ni bêtes, ni arbres, ni eau pour gêner.
    private const int TrialY = 236, TrialRadius = 9;
    private BlockPos _spot;
    private string _trialShots = "";
    private string _trial_ = "";
    private int _oks, _kos;

    public async void RunTrials(string capture, string wanted)
    {
        _trialShots = capture.EndsWith(".png") ? capture[..^4] : capture;
        var all = new (string Name, Func<Task> Run)[]
        {
            ("seau", TrialBucket), ("eau", TrialWater), ("pelle", TrialShovel), ("cisailles", TrialShears), ("peche", TrialRod),
            ("feu", TrialCampfire), ("rosee", TrialDew), ("vue", TrialSpyglass), ("instruments", TrialInstruments),
            ("torche", TrialTorch), ("echafaudage", TrialScaffold), ("tonneau", TrialBarrel), ("panneau", TrialSign),
            ("cadre", TrialFrame), ("tableau", TrialPainting), ("gateau", TrialCake), ("pousse", TrialSapling),
            ("couleurs", TrialColors), ("nourriture", TrialFood), ("armure", TrialArmor), ("armes", TrialWeapons),
            ("portes", TrialDoors), ("echelle", TrialLadder), ("coffre", TrialChest), ("lit", TrialBed),
            ("four", TrialFurnace), ("etabli", TrialWorkbench), ("autel", TrialAltar), ("culture", TrialFarm),
            ("filet", TrialNet), ("grappin", TrialGrapple), ("flute", TrialFlute), ("interface", TrialInterface),
            ("tenus", TrialHeld), ("reperes", TrialWaypoints), ("objets", TrialDrops), ("tortue", TrialTurtle),
            ("cinematique", TrialCinematic),
        };
        try
        {
            while (!WorldReady) await Pause(0.2);
            var spawn = _world.Generator.FindSpawn();
            _spot = new BlockPos(spawn.X, TrialY, spawn.Z);
            Pointer.Mode = Input.MouseModeEnum.Captured;
            Paused = false;
            Place(_spot.X, _spot.Y, _spot.Z);
            await Pause(1);
            while (!WorldReady) await Pause(0.2);
            var names = wanted.Split(',');
            foreach (var (name, run) in all)
            {
                if (wanted != "1" && !names.Contains(name)) continue;
                _trial_ = name;
                try
                {
                    await Reset();
                    await run();
                }
                catch (Exception e)
                {
                    Check("essai interrompu", false, e.ToString());
                }
                ReleaseEverything();
            }
        }
        finally
        {
            GD.Print($"ESSAIS TERMINES ok={_oks} ko={_kos}");
            GetTree().Quit();
        }
    }

    private void Check(string what, bool ok, string detail = "")
    {
        if (ok) _oks++;
        else _kos++;
        GD.Print($"ESSAI {(ok ? "OK" : "KO")} [{_trial_}] {what}{(ok || detail.Length == 0 ? "" : " — " + detail)}");
    }

    // ----- Les gestes -----

    private async Task Pause(double seconds)
    {
        var until = Godot.Time.GetTicksMsec() + (ulong)(seconds * 1000);
        do await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        while (Godot.Time.GetTicksMsec() < until);
    }

    private readonly HashSet<Key> _downKeys = [];
    private readonly HashSet<MouseButton> _downButtons = [];

    private void SendKey(Key key, bool pressed, char letter = '\0')
    {
        if (pressed) _downKeys.Add(key);
        else _downKeys.Remove(key);
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed, Unicode = letter });
    }

    private async Task Tap(Key key)
    {
        SendKey(key, true);
        await Pause(0.08);
        SendKey(key, false);
        await Pause(0.12);
    }

    private Task Tap(Act act) => Tap((Key)Keys[act]);

    private async Task Hold(Act act, double seconds)
    {
        SendKey((Key)Keys[act], true);
        await Pause(seconds);
        SendKey((Key)Keys[act], false);
        await Pause(0.1);
    }

    private async Task Type(string text)
    {
        foreach (var letter in text)
        {
            var key = letter is >= 'a' and <= 'z' ? (Key)(letter - 32) : letter == ' ' ? Key.Space : Key.None;
            Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true, Unicode = letter });
            Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
            await Pause(0.01);
        }
    }

    private void SendButton(MouseButton button, bool pressed, Vector2? at = null)
    {
        var position = at ?? GetViewport().GetFinalTransform() * (GetViewport().GetVisibleRect().Size / 2);
        if (pressed) _downButtons.Add(button);
        else _downButtons.Remove(button);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = pressed, Position = position, GlobalPosition = position });
    }

    private async Task Click(MouseButton button, double held = 0.06)
    {
        SendButton(button, true);
        await Pause(held);
        SendButton(button, false);
        await Pause(0.3);
    }

    private Task RightClick(double held = 0.06) => Click(MouseButton.Right, held);
    private Task LeftClick(double held = 0.06) => Click(MouseButton.Left, held);

    /// <summary>Un vrai clic sur un élément de l'interface, au milieu de lui.</summary>
    private async Task ClickOn(Control? control, MouseButton button = MouseButton.Left)
    {
        if (control is null || !control.IsVisibleInTree())
        {
            Check("élément à cliquer visible", false, control?.ToString() ?? "absent");
            return;
        }
        var at = GetViewport().GetFinalTransform() * (control.GetGlobalTransformWithCanvas() * (control.Size / 2));
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Pause(0.05);
        SendButton(button, true, at);
        await Pause(0.06);
        SendButton(button, false, at);
        await Pause(0.2);
    }

    private void ReleaseEverything()
    {
        foreach (var key in _downKeys.ToArray()) SendKey(key, false);
        foreach (var button in _downButtons.ToArray()) SendButton(button, false);
    }

    private static IEnumerable<T> Find<T>(Node root) where T : Node
    {
        foreach (var child in root.GetChildren(true))
        {
            if (child is T wanted) yield return wanted;
            foreach (var deeper in Find<T>(child)) yield return deeper;
        }
    }

    private Button? ButtonNamed(string text) =>
        Find<Button>(GetTree().Root).FirstOrDefault(b => b.Text.StartsWith(text) && b.IsVisibleInTree());

    private static T Secret<T>(object owner, string field) =>
        (T)owner.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(owner)!;

    private InventoryPanel Panel => Find<InventoryPanel>(_hud).First();
    private SlotButton BagCell(int index) => Secret<SlotButton[]>(Panel, "_slots")[index];

    private async Task Shot(string name)
    {
        await Pause(0.15);
        RenderingServer.ForceDraw();
        GetViewport().GetTexture().GetImage().SavePng($"{_trialShots}{name}.png");
    }

    // ----- Le décor -----

    private void Set(BlockPos p, Block block)
    {
        _world.SetBlock(p, block);
        _view.Refresh(p);
    }

    /// <summary>Une case du décor, comptée depuis le centre : x vers l'est, y au-dessus du sol (0), z vers soi.</summary>
    private BlockPos Cell(int x, int y, int z) => _spot.Offset(x, y, z);

    private void Place(double x, double y, double z)
    {
        (_body.X, _body.Y, _body.Z, _body.VelocityY, _body.Flying) = (x + 0.5, y, z + 0.5, 0, false);
    }

    private async Task Reset()
    {
        ReleaseEverything();
        if (_hud.Chat.IsOpen) await Tap(Key.Escape);
        if (_signs.IsOpen) await Tap(Key.Escape);
        if (_hud.PanelOpen) ToggleInventory();
        if (_hud.MapOpen) ToggleMap();
        foreach (var mark in _waypoints.All.ToArray()) _waypoints.Remove(mark.Id);
        _waypoints.Track(null);
        Paused = false;
        Pointer.Mode = Input.MouseModeEnum.Captured;
        for (var x = -TrialRadius; x <= TrialRadius; x++)
        for (var z = -TrialRadius; z <= TrialRadius; z++)
        {
            for (var y = -3; y <= 9; y++) Set(Cell(x, y, z), y == 0 ? Block.Planches : Block.Air);
        }
        Place(_spot.X, _spot.Y + 1, _spot.Z);
        (_yaw, _pitch) = (0, -0.3f);
        Array.Clear(_bag.Slots);
        _dropped.Clear();
        _bag.Overflow.Clear();
        _bag.Waiting.Clear();
        _vitals.Load(new VitalsState(20, 20));
        foreach (var creature in _wildlife.All.ToArray()) _wildlife.Tame(creature.Id);
        _fishing = null;
        StopFishing();
        ForcedRain = 0;
        Time = 0.35;
        _actionCooldown = 0;
        _home = null;
        // Les flèches plantées d'un essai précédent ne comptent pas dans le suivant.
        Secret<List<Shot>>(_wildlife, "_shots").Clear();
        Select(0);
        _hud.Refresh();
        await Pause(0.35);
        _actionCooldown = 0;
    }

    private void Give(int item, int count = 1, int slot = 0)
    {
        _bag.Slots[slot] = new Stack(item, count);
        // Donné comme s'il venait d'être ramassé : ses recettes se découvrent.
        _bag.Discovered.Add(item);
        _hud.Refresh();
    }

    private void Give(Block block, int count = 1, int slot = 0) => Give((int)block, count, slot);

    private Vector3 Eye => new((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);

    private void LookAtPoint(Vector3 point)
    {
        var d = point - Eye;
        _yaw = Mathf.Atan2(-d.X, -d.Z);
        _pitch = Mathf.Atan2(d.Y, new Vector2(d.X, d.Z).Length());
    }

    /// <summary>Vise un point de la case (0 à 1 sur chaque axe) ; par défaut le milieu.</summary>
    private async Task Aim(BlockPos p, float x = 0.5f, float y = 0.5f, float z = 0.5f)
    {
        LookAtPoint(new Vector3(p.X + x, p.Y + y, p.Z + z));
        await Pause(0.08);
    }

    private Block Now(BlockPos p) => _world.Peek(p) ?? Block.Air;
    private int Have(int item) => _bag.Count(item);
    private int Have(Block block) => _bag.Count((int)block);
    private string ItemName(int item) => item == 0 ? "rien" : Items.Get(item).Name;

    private string Aimed() => Target() is { } h ? $"vise {Now(h.Block)} en {h.Block.X - _spot.X},{h.Block.Y - _spot.Y},{h.Block.Z - _spot.Z}" : "ne vise rien";
    private string Bagged() => string.Join(", ", _bag.Slots.Where(s => s is not null).Select(s => $"{ItemName(s!.Item)} ×{s.Count}"));

    private ulong _broken;

    private async Task Mine(BlockPos p, double seconds)
    {
        await Aim(p);
        SendButton(MouseButton.Left, true);
        var until = Godot.Time.GetTicksMsec() + (ulong)(seconds * 1000);
        var was = Now(p);
        while (Godot.Time.GetTicksMsec() < until && Now(p) == was) await Pause(0.02);
        _broken = Godot.Time.GetTicksMsec();
        SendButton(MouseButton.Left, false);
        await Pause(0.2);
        if (Now(p) != was) await Collect();
    }

    /// <summary>Va chercher ce qui est tombé, puis revient à sa place.</summary>
    private async Task Collect()
    {
        var back = (_body.X, _body.Y, _body.Z, _body.Flying);
        await Pause(1);
        foreach (var drop in _dropped.All.ToArray())
        {
            (_body.X, _body.Y, _body.Z, _body.VelocityY, _body.Flying) = (drop.X, drop.Y, drop.Z, 0, true);
            await Pause(0.1);
        }
        (_body.X, _body.Y, _body.Z, _body.Flying) = back;
        _body.VelocityY = 0;
        await Pause(0.1);
    }

    private async Task TrialDrops()
    {
        var block = Cell(0, 1, -3);
        Set(block, Block.Planches);
        Set(Cell(-1, 1, -3), Block.Terre);
        Give(Items.HachePierre);
        await Aim(block);
        SendButton(MouseButton.Left, true);
        var until = Godot.Time.GetTicksMsec() + 8000;
        while (Godot.Time.GetTicksMsec() < until && Now(block) != Block.Air) await Pause(0.02);
        SendButton(MouseButton.Left, false);
        await Pause(1);
        Check("le bloc cassé tombe au lieu d'aller dans le sac", Have(Block.Planches) == 0 && _dropped.All.Count == 1, Bagged());
        // Quelques autres, pour la photo : un outil, une pomme de chaque forme.
        _dropped.Spawn(new Stack(Items.EpeeLunargent, 1), _spot.X + 1.5, _spot.Y + 1.2, _spot.Z - 1.8);
        _dropped.Spawn(new Stack((int)Block.Pierre, 12), _spot.X - 0.7, _spot.Y + 1.2, _spot.Z - 1.8);
        _dropped.Spawn(new Stack(Items.Baie, 1), _spot.X + 0.4, _spot.Y + 1.2, _spot.Z - 1.9);
        (_yaw, _pitch) = (0, -0.55f);
        await Pause(0.8);
        await Shot("objets-au-sol");
        await Hold(Act.Forward, 0.7);
        await Pause(0.3);
        Check("on les ramasse en passant à côté", Have(Block.Planches) == 1 && Have(Items.Baie) == 1 && _dropped.All.Count == 0,
            $"{Bagged()} ; au sol {_dropped.All.Count}");

        Place(_spot.X, _spot.Y + 1, _spot.Z);
        (_yaw, _pitch) = (0, -0.3f);
        Array.Clear(_bag.Slots);
        Give(Block.Pierre, 5);
        await Tap(Act.Drop);
        await Pause(2.5);
        Check("la touche jette un objet, qui reste loin", Have(Block.Pierre) == 4 && _dropped.All.Count == 1, $"{Bagged()} ; au sol {_dropped.All.Count}");

        _dropped.Clear();
        ToggleInventory();
        await Pause(0.3);
        var outside = GetViewport().GetFinalTransform() * new Vector2(30, 30);
        await ClickOn(BagCell(0));
        SendButton(MouseButton.Right, true, outside);
        await Pause(0.06);
        SendButton(MouseButton.Right, false, outside);
        await Pause(0.2);
        Check("clic droit dehors : un seul part", Have(Block.Pierre) == 3, Bagged());
        SendButton(MouseButton.Left, true, outside);
        await Pause(0.06);
        SendButton(MouseButton.Left, false, outside);
        await Pause(0.2);
        Check("clic dehors : toute la pile part", Have(Block.Pierre) == 0, Bagged());

        Give(Block.Terre, 9, 2);
        var cell = BagCell(2);
        var from = GetViewport().GetFinalTransform() * (cell.GetGlobalTransformWithCanvas() * (cell.Size / 2));
        SendButton(MouseButton.Left, true, from);
        await Pause(0.1);
        SendButton(MouseButton.Left, false, outside);
        await Pause(0.2);
        Check("glisser hors du sac jette la pile", Have(Block.Terre) == 0 && _dropped.All.Sum(d => d.Stack.Count) == 13,
            $"{Bagged()} ; au sol {_dropped.All.Sum(d => d.Stack.Count)}");

        // Le clic droit sur une case partage toujours la pile.
        Give(Block.Terre, 8, 2);
        await ClickOn(BagCell(2), MouseButton.Right);
        Check("le clic droit sur une case la partage", _bag.Slots[2]?.Count == 4 && Have(Block.Terre) == 8, Bagged());
        ToggleInventory();

        _dropped.Clear();
        for (var i = 0; i < Bag.Size; i++) _bag.Slots[i] = new Stack((int)Block.Sable, 64);
        _dropped.Spawn(new Stack((int)Block.Pierre, 1), _body.X, _body.Y + 0.5, _body.Z);
        await Pause(1.2);
        Check("sac plein : l'objet reste par terre", _dropped.All.Count == 1);
    }

    private async Task<double> TimeToBreak(BlockPos p)
    {
        var start = Godot.Time.GetTicksMsec();
        await Mine(p, 12);
        // Le temps de casser seulement : aller ramasser ensuite ne compte pas.
        return (_broken - start) / 1000.0;
    }

    private Creature Beast(Species species, int x, int z)
    {
        var c = _wildlife.Add(species, _spot.X + x + 0.5, _spot.Y + 1, _spot.Z + z + 0.5);
        return c;
    }

    /// <summary>Vise le milieu de la bête ; avec une arme à tir en cloche, un peu au-dessus.</summary>
    private async Task AimAt(Creature c)
    {
        var (_, bottom, top) = Wildlife.Hitbox(c.Species);
        var point = new Vector3((float)c.X, (float)c.Y + (bottom + top) / 2, (float)c.Z);
        if (Arms.Of(Held) is { Shoots: true } arm)
        {
            var flight = Eye.DistanceTo(point) / (float)arm.Speed;
            point.Y += 0.5f * (float)arm.Gravity * flight * flight;
        }
        LookAtPoint(point);
        await Task.CompletedTask;
    }

    private static int Wounds(Creature c) => (int)typeof(Creature)
        .GetField("Wounds", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(c)!;

    // ----- Les essais -----

    private async Task TrialBucket()
    {
        // Un fond sous les bassins : sans lui l'eau s'écoulerait dans le vide.
        for (var x = -6; x <= 4; x++)
        for (var z = -7; z <= -1; z++) Set(Cell(x, -1, z), Block.Planches);
        var pool = Cell(0, 0, -3);
        Set(pool, Block.Eau);
        Give(Items.Seau);
        await Aim(pool, y: 0.9f);
        await RightClick();
        Check("le seau vide ramasse l'eau", Now(pool) == Block.Air && Held == Items.SeauEau, $"case={Now(pool)} main={ItemName(Held)}");
        var ground = Cell(2, 0, -3);
        await Aim(ground, y: 1);
        await RightClick();
        Check("le seau d'eau se verse au sol", Now(Cell(2, 1, -3)) == Block.Eau && Held == Items.Seau, $"case={Now(Cell(2, 1, -3))} main={ItemName(Held)} {Aimed()}");
        await Shot("seau-verse");

        // Une mer ne se vide pas : une case entourée d'eau reste pleine.
        for (var x = -1; x <= 1; x++)
        for (var z = -1; z <= 1; z++) Set(Cell(x - 3, 0, z - 3), Block.Eau);
        Give(Items.Seau);
        await Aim(Cell(-3, 0, -3), y: 0.9f);
        await RightClick();
        Check("une grande eau ne se vide pas", Now(Cell(-3, 0, -3)) == Block.Eau && Held == Items.SeauEau, $"case={Now(Cell(-3, 0, -3))} main={ItemName(Held)}");

        var lava = Cell(0, 0, -4);
        Set(lava, Block.Lave);
        Give(Items.Seau);
        await Aim(lava, y: 0.9f);
        await RightClick();
        Check("le seau vide ramasse la lave", Now(lava) == Block.Air && Held == Items.SeauLave, $"case={Now(lava)} main={ItemName(Held)}");
        Set(lava, Block.Eau);
        await Aim(lava, y: 0.9f);
        await RightClick();
        Check("la lave versée dans l'eau fait du basalte", Now(lava) == Block.Basalte && Held == Items.Seau, $"case={Now(lava)} main={ItemName(Held)} {Aimed()}");

        // Plusieurs seaux vides en pile : un seul se remplit.
        Set(pool, Block.Eau);
        Give(Items.Seau, 3);
        await Aim(pool, y: 0.9f);
        await RightClick();
        Check("une pile de seaux n'en remplit qu'un", Have(Items.Seau) == 2 && Have(Items.SeauEau) == 1, Bagged());
    }

    /// <summary>La pire et la moyenne des durées d'image pendant ce temps, en millisecondes.</summary>
    private async Task<(double Mean, double Worst)> Frames(double seconds)
    {
        var start = Godot.Time.GetTicksUsec();
        var last = start;
        double worst = 0;
        var count = 0;
        while (Godot.Time.GetTicksUsec() - start < seconds * 1e6)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var now = Godot.Time.GetTicksUsec();
            worst = Math.Max(worst, (now - last) / 1000.0);
            last = now;
            count++;
        }
        return ((last - start) / 1000.0 / Math.Max(1, count), worst);
    }

    private int Wet(Func<Block, bool> wanted)
    {
        var n = 0;
        for (var x = -TrialRadius; x <= TrialRadius; x++)
        for (var z = -TrialRadius; z <= TrialRadius; z++)
        for (var y = 1; y <= 9; y++)
            if (wanted(Now(Cell(x, y, z)))) n++;
        return n;
    }

    private async Task TrialWater()
    {
        // Un plancher et un rebord : rien ne tombe dans le vide.
        for (var x = -TrialRadius; x <= TrialRadius; x++)
        for (var z = -TrialRadius; z <= TrialRadius; z++)
            if (Math.Abs(x) == TrialRadius || Math.Abs(z) == TrialRadius) Set(Cell(x, 1, z), Block.Pierre);
        Place(_spot.X, _spot.Y + 3, _spot.Z + 1);
        _body.Flying = true;
        (_yaw, _pitch) = (0, -0.8f);
        Give(Items.SeauEau);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        await Pause(3);
        var source = Cell(0, 1, -2);
        Check("l'eau du seau s'étale en descendant", Now(source) == Block.Eau && Fluids.IsWaterFlow(Now(Cell(3, 1, -2))) &&
            Fluids.Height(Now(Cell(1, 1, -2))) > Fluids.Height(Now(Cell(3, 1, -2))), $"{Now(source)} {Now(Cell(1, 1, -2))} {Now(Cell(3, 1, -2))}");
        await Shot("eau-etalee");

        // Le courant emporte qui se tient dedans.
        Place(_spot.X + 2, _spot.Y + 1, _spot.Z - 2);
        var from = _body.X;
        await Pause(1.5);
        Check("le courant pousse doucement", _body.X > from + 0.3, $"{from:F2} → {_body.X:F2}");
        await Shot("eau-dedans");

        Place(_spot.X, _spot.Y + 3, _spot.Z + 1);
        _body.Flying = true;
        Give(Items.Seau);
        await Aim(source, y: 0.9f);
        await RightClick();
        await Pause(6);
        Check("la source ramassée, l'eau se retire", Wet(b => Blocks.IsWater(b)) == 0 && Held == Items.SeauEau, $"reste={Wet(b => Blocks.IsWater(b))} main={ItemName(Held)}");

        Give(Items.SeauLave);
        await Aim(Cell(-2, 0, -2), y: 1);
        await RightClick();
        await Pause(8);
        Check("la lave coule moins loin", Fluids.IsLavaFlow(Now(Cell(1, 1, -2))) && !Fluids.IsLava(Now(Cell(2, 1, -2))),
            $"{Now(Cell(1, 1, -2))} {Now(Cell(2, 1, -2))}");
        await Shot("lave-etalee");
        Set(Cell(3, 1, -2), Block.Eau);
        await Pause(4);
        Check("l'eau qui rejoint la lave fait de la roche", Wet(b => b is Block.Pierre or Block.Basalte) > 8 * TrialRadius, $"roche={Wet(b => b is Block.Pierre or Block.Basalte)}");
        await Shot("eau-lave");

        // Une réserve « d'origine » derrière un mur : rien ne bouge tant que le mur tient.
        await Reset();
        for (var x = -TrialRadius; x <= TrialRadius; x++)
        for (var z = -TrialRadius; z <= TrialRadius; z++)
            if (Math.Abs(x) == TrialRadius || Math.Abs(z) == TrialRadius) Set(Cell(x, 1, z), Block.Pierre);
        _world.Fluids.Enabled = false;
        for (var x = -4; x <= 4; x++)
        for (var y = 1; y <= 2; y++)
        {
            for (var z = -8; z <= -5; z++) Set(Cell(x, y, z), Math.Abs(x) == 4 || z == -8 ? Block.Pierre : Block.Eau);
            Set(Cell(x, y, -4), Block.Pierre);
        }
        _world.Fluids.Enabled = true;
        Set(Cell(0, 1, -1), Block.Planches);
        await Pause(1);
        Check("l'eau d'origine ne bouge pas", _world.Fluids.Pending == 0 && Now(Cell(0, 1, -3)) == Block.Air);
        Give(Items.PiocheLunargent);
        await Mine(Cell(0, 1, -4), 6);
        await Pause(3);
        Check("le mur percé, l'eau entre", Fluids.IsWaterFlow(Now(Cell(0, 1, -4))) && Fluids.IsWaterFlow(Now(Cell(0, 1, -2))),
            $"{Now(Cell(0, 1, -4))} {Now(Cell(0, 1, -2))}");
        Place(_spot.X, _spot.Y + 4, _spot.Z + 4);
        _body.Flying = true;
        (_yaw, _pitch) = (0, -0.55f);
        await Shot("eau-breche");

        // La fluidité : beaucoup d'eau d'un coup.
        await Reset();
        Place(_spot.X, _spot.Y + 7, _spot.Z + 8);
        _body.Flying = true;
        (_yaw, _pitch) = (0, -0.6f);
        await Pause(2);
        var calm = await Frames(5);
        _worstFlowMs = 0;
        for (var x = -6; x <= 6; x += 6)
        for (var z = -6; z <= 6; z += 6) Set(Cell(x, 6, z), Block.Eau);
        var busy = await Frames(5);
        GD.Print($"ESSAI MESURE image au calme {calm.Mean:F2} ms (pire {calm.Worst:F1}), pendant l'inondation {busy.Mean:F2} ms (pire {busy.Worst:F1}), " +
                 $"calcul de l'eau au pire {_worstFlowMs:F2} ms, cases mouillées {Wet(b => Blocks.IsWater(b))}");
        Check("l'inondation ne fige pas le jeu", _worstFlowMs < 8 && busy.Mean < calm.Mean * 1.5 + 2, $"{busy.Mean:F2} contre {calm.Mean:F2} ms");
        await Shot("eau-chutes");
    }

    private async Task TrialShovel()
    {
        var soil = Cell(0, 0, -3);
        Set(soil, Block.Herbe);
        Set(soil.Offset(0, 1, 0), Block.HerbeHaute);
        Give(Items.PelleBois);
        await Aim(soil, y: 1);
        await Aim(soil.Offset(0, 0, 0), y: 0.98f, z: 0.9f);
        await RightClick();
        Check("la pelle trace un sentier", Now(soil) == Block.Sentier, $"case={Now(soil)} {Aimed()}");
        Check("la pelle s'use en traçant", _bag.Slots[0] is { Wear: > 0 });
        await Shot("pelle-sentier");

        Give(0 + Items.PelleLunargent);
        Set(Cell(1, 1, -3), Block.Terre);
        var fast = await TimeToBreak(Cell(1, 1, -3));
        Give(Items.Baton);
        Set(Cell(-1, 1, -3), Block.Terre);
        var slow = await TimeToBreak(Cell(-1, 1, -3));
        Check("la pelle creuse la terre plus vite", fast < slow * 0.7, $"pelle={fast:F2}s sans={slow:F2}s");
        Set(soil.Offset(0, 1, 0), Block.Air);
        Array.Clear(_bag.Slots);
        // Sans rien dessous, la terre tomberait dans le vide sous le plancher d'essai.
        Set(soil.Offset(0, -1, 0), Block.Pierre);
        await Mine(soil, 5);
        Check("un sentier cassé rend de la terre", Now(soil) == Block.Air && Have(Block.Terre) == 1, Bagged());
    }

    private async Task TrialShears()
    {
        var leaves = Cell(0, 2, -3);
        Set(leaves, Block.Feuillage);
        Give(Items.Cisailles);
        var time = await TimeToBreak(leaves);
        Check("les cisailles coupent le feuillage d'un coup", Now(leaves) == Block.Air && time < 0.8, $"case={Now(leaves)} temps={time:F2}s");
        Check("le feuillage coupé se ramasse", Have(Block.Feuillage) == 1, Bagged());

        var sheep = Beast(Species.Pelotin, 0, -3);
        Give(Items.Cisailles);
        await Pause(0.2);
        await AimAt(sheep);
        await RightClick();
        Check("les cisailles tondent un pelotin sauvage", Have(Items.Duvet) > 0, Bagged());
        Check("les cisailles s'usent en tondant", _bag.Slots[0] is { Wear: > 0 });
        await Shot("cisailles-pelotin");
    }

    private async Task TrialRod()
    {
        for (var x = -2; x <= 2; x++)
        for (var z = -8; z <= -4; z++) Set(Cell(x, 0, z), Block.Eau);
        Give(Items.CanneAPeche);
        await Aim(Cell(0, 0, -6), y: 0.9f);
        await RightClick();
        Check("la ligne est lancée", _fishing is { Cast: true } && _bobber is not null);
        await Shot("peche-ligne");
        var until = Godot.Time.GetTicksMsec() + 20000;
        while (Godot.Time.GetTicksMsec() < until && _fishing is { Biting: false }) await Pause(0.05);
        Check("ça mord dans les vingt secondes", _fishing is { Biting: true });
        await RightClick();
        Check("ferrer remonte une prise", _bag.Slots.Skip(1).Any(s => s is not null) && _bobber is null, Bagged());
        Check("la canne s'use", _bag.Slots[0] is { Wear: > 0 });
        await RightClick();
        await Pause(0.3);
        Give(Items.Baton);
        await Pause(0.3);
        Check("changer d'objet range la ligne", _bobber is null && _fishing is { Cast: false });
        Give(Items.CanneAPeche);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        Check("pas de pêche sur le sol", _bobber is null);
    }

    private async Task TrialCampfire()
    {
        var fire = Cell(0, 1, -3);
        Give(Block.FeuDeCamp);
        await Aim(Cell(0, 0, -3), y: 1);
        await RightClick();
        Check("le feu de camp se pose", Now(fire) == Block.FeuDeCamp && Held == 0, $"case={Now(fire)} {Aimed()}");
        Give(Items.Briquet);
        await Aim(fire, y: 0.15f);
        await RightClick();
        Check("le briquet allume", Now(fire) == Block.FeuDeCampAllume, $"case={Now(fire)} {Aimed()}");
        await Shot("feu-allume");
        Check("le feu allumé sert de four", NearStation(Station.Furnace));
        var recipe = Recipes.List.First(r => r.Result == Items.ViandeCuite);
        Give(Items.ViandeCrue, 2, 1);
        foreach (var (item, count) in recipe.Needs.Where(n => n.Item != Items.ViandeCrue).Select((n, i) => (n.Item, n.Count))) Give(item, count, 2);
        await Tap(Act.Bag);
        var panel = Panel;
        var search = Secret<LineEdit>(panel, "_search");
        await ClickOn(search);
        await Type("viande");
        await Pause(0.2);
        var cell = Secret<GridContainer>(panel, "_results").GetChildren().OfType<SlotButton>()
            .FirstOrDefault(c => c.TooltipText.StartsWith(Items.Get(Items.ViandeCuite).Name));
        await ClickOn(cell);
        await ClickOn(ButtonNamed("Fabriquer"));
        Check("on cuit la viande au feu de camp", Have(Items.ViandeCuite) == 1, Bagged());
        await Shot("feu-cuisine");
        await Tap(Key.Escape);
        Check("Échap ferme le sac", !_hud.PanelOpen && !Paused);
        Give(Items.Briquet);
        await Aim(fire, y: 0.15f);
        await RightClick();
        Check("le briquet éteint", Now(fire) == Block.FeuDeCamp, $"case={Now(fire)}");
        Set(fire, Block.FeuDeCampAllume);
        Place(fire.X, fire.Y + 0.4, fire.Z);
        var before = _vitals.Health;
        await Pause(1.2);
        Check("marcher dans le feu brûle", _vitals.Health < before, $"vie={_vitals.Health:F1}");
    }

    private async Task TrialDew()
    {
        var soil = Cell(0, 0, -3);
        Set(soil, Block.Labour);
        Set(soil.Offset(0, 1, 0), Block.Pousse);
        Give(Items.Rosee, 3);
        await Aim(soil.Offset(0, 1, 0), y: 0.2f);
        await RightClick();
        Check("la rosée mûrit le blé", Now(soil.Offset(0, 1, 0)) == Block.BleMur && Have(Items.Rosee) == 2, $"case={Now(soil.Offset(0, 1, 0))} {Bagged()}");
        var grass = Cell(3, 0, -3);
        for (var x = -2; x <= 2; x++)
        for (var z = -2; z <= 2; z++) Set(grass.Offset(x, 0, z), Block.Herbe);
        await Aim(grass, y: 1);
        await RightClick();
        var flowers = 0;
        for (var x = -3; x <= 3; x++)
        for (var z = -3; z <= 3; z++) flowers += Now(grass.Offset(x, 1, z)) != Block.Air ? 1 : 0;
        Check("la rosée fleurit l'herbe", flowers > 0 && Have(Items.Rosee) == 1, $"fleurs={flowers}");
        await Aim(Cell(-3, 0, -3), y: 1);
        await RightClick();
        Check("la rosée ne se perd pas sur les planches", Have(Items.Rosee) == 1);
        var sapling = Cell(-4, 1, -4);
        Set(Cell(-4, 0, -4), Block.Terre);
        Set(sapling, Block.PousseArbre);
        Give(Items.Rosee, 20);
        for (var i = 0; i < 14 && Now(sapling) == Block.PousseArbre; i++)
        {
            await Aim(sapling, y: 0.3f);
            await RightClick();
        }
        Check("la rosée fait lever une pousse", Now(sapling) == Block.Tronc, $"case={Now(sapling)} restent={Have(Items.Rosee)}");
        await Aim(sapling.Offset(0, 2, 0));
        await Shot("rosee-arbre");
    }

    private async Task TrialSpyglass()
    {
        Give(Items.LongueVue);
        await Pause(0.3);
        var normal = _camera.Fov;
        await Shot("vue-normale");
        SendButton(MouseButton.Right, true);
        await Pause(0.8);
        Check("la longue-vue grossit", _camera.Fov < 30, $"champ={_camera.Fov:F0}");
        await Shot("vue-zoom");
        SendButton(MouseButton.Right, false);
        await Pause(0.8);
        Check("on revient à la vue normale", Math.Abs(_camera.Fov - normal) < 2 && _hands.Visible, $"champ={_camera.Fov:F0}");
    }

    private async Task TrialInstruments()
    {
        var label = Secret<Label>(_hud, "_instrument");
        Give(Items.Boussole);
        await Pause(0.3);
        Check("la boussole indique une direction", label.Visible && label.Text.Length > 0, label.Text);
        await Shot("boussole");
        Give(Items.Horloge);
        await Pause(0.3);
        Check("le sablier donne l'heure", label.Visible && label.Text.Length > 0, label.Text);
        await Shot("sablier");
        Give(Items.Baton);
        await Pause(0.3);
        Check("la ligne disparaît avec un autre objet", !label.Visible);
    }

    private async Task TrialTorch()
    {
        var at = Cell(0, 1, -3);
        Give(Block.Torche, 2);
        await Aim(Cell(0, 0, -3), y: 1);
        await RightClick();
        Check("la torche se pose", Now(at) == Block.Torche && Have(Block.Torche) == 1, $"case={Now(at)} {Aimed()}");
        Time = 0.75;
        await Pause(0.6);
        await Shot("torche-nuit");
        await Mine(at, 1.5);
        Check("la torche cassée se ramasse", Now(at) == Block.Air && Have(Block.Torche) == 2, $"case={Now(at)} {Bagged()} {Aimed()}");
    }

    private async Task TrialScaffold()
    {
        var foot = Cell(0, 1, -2);
        Give(Block.Echafaudage, 8);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        Check("l'échafaudage se pose", Now(foot) == Block.Echafaudage, $"case={Now(foot)} {Aimed()}");
        for (var i = 0; i < 4; i++)
        {
            await Aim(foot, x: 0.06f, y: 0.5f, z: 0.94f);
            await RightClick();
        }
        var tall = 0;
        while (Now(foot.Offset(0, tall, 0)) == Block.Echafaudage) tall++;
        Check("cliquer dessus monte la colonne", tall == 5 && Have(Block.Echafaudage) == 3, $"hauteur={tall} {Bagged()} {Aimed()}");
        await Shot("echafaudage");
        (_yaw, _pitch) = (0, 0);
        SendKey((Key)Keys[Act.Forward], true);
        await Pause(0.45);
        SendKey((Key)Keys[Act.Forward], false);
        await Hold(Act.Jump, 1.4);
        var high = _body.Y - _spot.Y - 1;
        Check("on grimpe dans l'échafaudage", high > 2, $"monté de {high:F1} ; place z={_body.Z - _spot.Z:F1}");
        await Hold(Act.Descend, 2);
        Check("C fait redescendre", _body.Y - _spot.Y - 1 < 0.3, $"hauteur={_body.Y - _spot.Y - 1:F1}");
        Place(_spot.X, _spot.Y + 1, _spot.Z);
        _vitals.Load(new VitalsState(20, 20));
        Array.Clear(_bag.Slots);
        _hud.Refresh();
        await Mine(foot, 2);
        var left = Enumerable.Range(0, 6).Count(i => Now(foot.Offset(0, i, 0)) == Block.Echafaudage);
        Check("casser le bas fait tout tomber", left == 0 && Have(Block.Echafaudage) == 5, $"restent={left} {Bagged()} {Aimed()}");
    }

    private async Task TrialBarrel()
    {
        var at = Cell(0, 1, -2);
        Give(Block.Tonneau);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        Check("le tonneau se pose", Now(at) == Block.Tonneau, $"case={Now(at)}");
        Give(Items.Baton, 7);
        await Aim(at);
        await RightClick();
        Check("clic droit ouvre le tonneau", _hud.PanelOpen && _chest == at, $"ouvert={_hud.PanelOpen}");
        await ClickOn(BagCell(0));
        Check("un clic range dans le tonneau", Have(Items.Baton) == 0 && _world.ChestAt(at)?[0]?.Count == 7, Bagged());
        await Shot("tonneau-ouvert");
        await ClickOn(Secret<List<SlotButton>>(Panel, "_chestSlots")[0]);
        Check("un clic reprend du tonneau", Have(Items.Baton) == 7, Bagged());
        await ClickOn(BagCell(0));
        await Tap(Act.Bag);
        Check("E ferme le tonneau", !_hud.PanelOpen && Pointer.Mode == Input.MouseModeEnum.Captured);
        await Mine(at, 4);
        Check("un tonneau plein ne se casse pas", Now(at) == Block.Tonneau, $"case={Now(at)}");
    }

    private async Task TrialSign()
    {
        var at = Cell(0, 1, -2);
        Give(Block.Panneau);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        Check("le panneau se pose et demande le texte", Essentials.IsSign(Now(at)) && _signs.IsOpen, $"case={Now(at)} ouvert={_signs.IsOpen}");
        await Type("bonjour les amis");
        await Shot("panneau-saisie");
        await Tap(Key.Enter);
        Check("Entrée valide le panneau", !_signs.IsOpen && _world.SignAt(at) == "bonjour les amis", $"texte={_world.SignAt(at)} ouvert={_signs.IsOpen}");
        Check("la discussion ne s'ouvre pas avec la même Entrée", !_hud.Chat.IsOpen);
        await Pause(0.8);
        await Aim(at, y: 0.65f);
        await Shot("panneau-ecrit");
        Array.Clear(_bag.Slots);
        _hud.Refresh();
        await RightClick();
        Check("clic droit rouvre le texte", _signs.IsOpen, Aimed());
        await Tap(Key.Escape);
        Check("Échap ferme sans ouvrir le menu", !_signs.IsOpen && !Paused && _world.SignAt(at) == "bonjour les amis", $"pause={Paused}");
        SendKey((Key)Keys[Act.Forward], false);
        await Mine(at, 3);
        Check("le panneau cassé se ramasse", Now(at) == Block.Air && Have(Block.Panneau) == 1, Bagged());
    }

    private async Task TrialFrame()
    {
        var wall = Cell(0, 2, -3);
        for (var x = -2; x <= 2; x++)
        for (var y = 1; y <= 3; y++) Set(Cell(x, y, -3), Block.Pierre);
        var at = Cell(0, 2, -2);
        Give(Block.Cadre);
        await Aim(wall, z: 1);
        await RightClick();
        Check("le cadre s'accroche au mur", Essentials.IsFrame(Now(at)), $"case={Now(at)} {Aimed()}");
        Give(Items.EpeeLunargent);
        await Aim(at, z: 0.05f);
        await RightClick();
        Check("le cadre expose l'objet", _world.ChestAt(at)?[0]?.Item == Items.EpeeLunargent && Held == 0, $"main={ItemName(Held)} {Aimed()}");
        await Pause(0.6);
        await Shot("cadre");
        await Aim(at, z: 0.05f);
        await RightClick();
        Check("clic droit reprend l'objet", _world.ChestAt(at)?[0] is null && Have(Items.EpeeLunargent) == 1, Bagged());
        await RightClick();
        Array.Clear(_bag.Slots);
        await Mine(at, 3);
        Check("casser un cadre garni rend tout", Have(Items.EpeeLunargent) == 1 && Have(Block.Cadre) == 1, $"{Bagged()} case={Now(at)}");
    }

    private async Task TrialPainting()
    {
        var wall = Cell(0, 2, -3);
        for (var x = -2; x <= 2; x++)
        for (var y = 1; y <= 3; y++) Set(Cell(x, y, -3), Block.Pierre);
        var at = Cell(0, 2, -2);
        Give(Essentials.Painting(0, 0));
        await Aim(wall, z: 1);
        await RightClick();
        Check("le tableau s'accroche", Essentials.IsPainting(Now(at)), $"case={Now(at)} {Aimed()}");
        var seen = new HashSet<Block> { Now(at) };
        for (var i = 0; i < 6; i++)
        {
            await Aim(at, z: 0.05f);
            await RightClick();
            seen.Add(Now(at));
            await Shot($"tableau{i}");
        }
        Check("main vide : les six toiles défilent", seen.Count == 6, $"{seen.Count} toiles");
        await Mine(at, 3);
        Check("le tableau cassé se ramasse", Have(Essentials.Painting(0, 0)) == 1, Bagged());
    }

    private async Task TrialCake()
    {
        var at = Cell(0, 1, -2);
        Give(Block.Gateau);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        Check("le gâteau se pose", Essentials.IsCake(Now(at)), $"case={Now(at)}");
        await Aim(at, y: 0.3f);
        await RightClick();
        Check("rassasié, on ne croque pas", Now(at) == Block.Gateau, $"case={Now(at)}");
        for (var i = 0; i < 6; i++)
        {
            _vitals.Load(new VitalsState(20, 2));
            await Aim(at, y: 0.3f);
            await RightClick(0.1);
            await Pause(0.3);
            if (i == 2) await Shot("gateau-entame");
        }
        Check("six parts et le gâteau est fini", Now(at) == Block.Air, $"case={Now(at)} {Aimed()}");
    }

    private async Task TrialSapling()
    {
        Set(Cell(0, 0, -2), Block.Terre);
        Give(Block.PousseArbre, 2);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        Check("la pousse se plante dans la terre", Now(Cell(0, 1, -2)) == Block.PousseArbre, $"case={Now(Cell(0, 1, -2))}");
        await Aim(Cell(2, 0, -2), y: 1);
        await RightClick();
        Check("la pousse refuse les planches", Now(Cell(2, 1, -2)) == Block.Air && Have(Block.PousseArbre) == 1, Bagged());
        Set(Cell(-2, 0, -2), Block.Herbe);
        foreach (var (kind, x) in new[] { (Block.PousseArgent, -4), (Block.PousseSombre, 4) })
        {
            Set(Cell(x, 0, -4), Block.Herbe);
            Set(Cell(x, 1, -4), kind);
            Check($"{Blocks.Get(kind).Name} devient un arbre", Growth.Tree(_world, Cell(x, 1, -4), new Random(1)).Count > 0);
        }
    }

    private async Task TrialColors()
    {
        var x = -3;
        foreach (var block in new[] { Essentials.Plaster(0), Essentials.Wool(3), Essentials.StainedGlass(8), Essentials.PlasterSlab(5), Essentials.PlasterStair(6), Essentials.Carpet(10) })
        {
            Give(block, 2);
            await Aim(Cell(x, 0, -2), y: 1);
            await RightClick();
            var placed = Now(Cell(x, 1, -2));
            Check($"{Blocks.Get(block).Name} se pose", Blocks.Get(placed).Item == block && Have(block) == 1, $"case={placed} {Aimed()}");
            x += 1;
        }
        await Aim(Cell(0, 1, -2), y: 0);
        await Shot("couleurs");
        // Contre le haut d'un mur, la dalle monte.
        Set(Cell(3, 2, -5), Block.Pierre);
        Give(Essentials.PlasterSlab(2), 1);
        await Aim(Cell(3, 2, -5), y: 0.8f, z: 1);
        await RightClick();
        Check("la dalle visée en haut se met en haut", Now(Cell(3, 2, -4)) == Essentials.PlasterSlab(2, true), $"case={Now(Cell(3, 2, -4))} {Aimed()}");
        await Mine(Cell(-3, 1, -2), 6);
        Check("l'enduit se casse", Now(Cell(-3, 1, -2)) == Block.Air, $"case={Now(Cell(-3, 1, -2))}");
    }

    private async Task TrialFood()
    {
        foreach (var food in new[] { Items.Baie, Items.Galette, Items.Pain, Items.Confiture, Items.Brochette, Items.Soupe, Items.PoissonGrille, Items.ViandeCrue, Items.ViandeCuite, Items.Ragout, Items.Baume, Items.Nectar })
        {
            _vitals.Load(new VitalsState(8, 6));
            Give(food, 2);
            (_yaw, _pitch) = (0, 0);
            var (health, belly) = (_vitals.Health, _vitals.Food);
            await RightClick();
            await Pause(1.4);
            var fed = _vitals.Food > belly + 0.1 || _vitals.Health > health + 0.5;
            // Le nectar ne se boit que si l'on a une sève à remplir.
            if (food == Items.Nectar && Have(food) == 2) continue;
            Check($"manger : {ItemName(food)}", fed && Have(food) == 1, $"reste={Have(food)} ventre={belly:F0}→{_vitals.Food:F0}");
        }
        _vitals.Load(new VitalsState(20, 20));
        Give(Items.Pain, 2);
        await RightClick();
        await Pause(0.5);
        Check("rassasié, on ne mange pas", Have(Items.Pain) == 2);
        _vitals.Load(new VitalsState(20, 4));
        Give(Items.Soupe, 2);
        SendButton(MouseButton.Right, true);
        await Pause(0.45);
        await Shot("manger");
        SendButton(MouseButton.Right, false);
    }

    private async Task TrialArmor()
    {
        double Fall()
        {
            var v = new Vitals { Gear = Gear.Of(_bag.Slots) };
            v.Hurt(10);
            return 20 - v.Health;
        }
        var bare = Fall();
        Give(Items.PlastronCuir, 1, 9);
        var leather = Fall();
        Give(Items.CasqueEcaille, 1, 10);
        Give(Items.PlastronEcaille, 1, 11);
        Give(Items.JambieresEcaille, 1, 12);
        var scales = Fall();
        await Pause(0.2);
        Check("les armures du sac protègent", leather < bare && scales < leather, $"rien={bare:F1} cuir={leather:F1} écaille={scales:F1}");
        Check("la parure est prise en compte par la partie", _vitals.Gear.Armor < 1, $"{_vitals.Gear}");
        Give(Items.CapeCarmine, 1, 13);
        Give(Items.BottesCarmine, 1, 14);
        Give(Items.TalismanAmbre, 1, 15);
        await Tap(Act.Bag);
        await Shot("armure-sac");
        await Tap(Act.Bag);
    }

    private async Task TrialWeapons()
    {
        foreach (var arm in Arms.All)
        {
            await Reset();
            var name = ItemName(arm.Item);
            Give(arm.Item, arm.Ammo == arm.Item ? 3 : 1);
            if (arm.Ammo != 0 && arm.Ammo != arm.Item) Give(arm.Ammo, 5, 1);
            await Pause(0.25);
            (_yaw, _pitch) = (0, 0);
            await Shot($"arme-{arm.Kind}");

            // Au contact.
            var deer = Beast(Species.CerfLanterne, 0, -3);
            await Pause(0.1);
            await AimAt(deer);
            await LeftClick();
            var hurt = !_wildlife.All.Contains(deer) || Wounds(deer) > 0;
            Check($"{name} : frappe au contact", hurt, $"blessures={Wounds(deer)}");
            foreach (var c in _wildlife.All.ToArray()) _wildlife.Tame(c.Id);
            await Pause(0.9);

            if (arm.Kind == ArmKind.Shield)
            {
                SendButton(MouseButton.Right, true);
                await Pause(0.5);
                Check($"{name} : clic droit lève le pavois", _guard);
                await Shot("arme-pavois-leve");
                SendButton(MouseButton.Right, false);
                await Pause(0.2);
                Check($"{name} : il s'abaisse quand on lâche", !_guard);
                continue;
            }
            if (!arm.Shoots) continue;

            (_yaw, _pitch) = (0, 0.1f);
            var ammo = Have(arm.Ammo);
            SendButton(MouseButton.Right, true);
            await Pause(arm.Draw + 0.2);
            if (arm.Draw > 0) await Shot($"arme-{arm.Kind}-bandee");
            SendButton(MouseButton.Right, false);
            await Pause(0.08);
            Check($"{name} : le tir part", _wildlife.Shots.Count > 0, $"tirs={_wildlife.Shots.Count}");
            if (arm.Ammo != 0) Check($"{name} : une munition dépensée", Have(arm.Ammo) == ammo - 1, $"{ammo}→{Have(arm.Ammo)}");
            await Pause(2.5);
            if (Arms.Returns(arm.Kind)) Check($"{name} : il revient", _wildlife.Shots.All(s => s.Weapon != arm.Item) && Have(arm.Item) == 1, $"tirs={_wildlife.Shots.Count}");

            // À distance.
            foreach (var c in _wildlife.All.ToArray()) _wildlife.Tame(c.Id);
            var far = Beast(Species.CerfLanterne, 0, -7);
            await Pause(0.1);
            await AimAt(far);
            SendButton(MouseButton.Right, true);
            await Pause(arm.Draw + 0.15);
            await AimAt(far);
            SendButton(MouseButton.Right, false);
            await Pause(1.2);
            Check($"{name} : le tir touche à sept blocs", !_wildlife.All.Contains(far) || Wounds(far) > 0 || far.Asleep, $"blessures={Wounds(far)}");

            if (arm.Ammo != 0 && arm.Ammo != arm.Item)
            {
                _bag.Slots[1] = null;
                await Pause(0.9);
                (_yaw, _pitch) = (0, 0.1f);
                // Un trait tiré plus tôt peut voler encore : on regarde seulement s'il en part un de plus.
                var flying = _wildlife.Shots.Count;
                await RightClick(0.2);
                Check($"{name} : sans munition, rien ne part", _wildlife.Shots.Count <= flying, $"{flying}→{_wildlife.Shots.Count}");
            }
        }
    }

    private async Task TrialCinematic()
    {
        (_seen, _newArrival, _scenesAllowed) = (new SeenCinematics(), true, true);
        await Pause(0.3);
        Check("l'arrivée lance la scène et cache l'affichage", InScene && !_hud.Visible);
        // En l'air : sans la scène, on tomberait et on se ferait mal.
        _body.Y += 30;
        var (height, health) = (_body.Y, _vitals.Health);
        await Pause(1.5);
        Check("pendant la scène, on ne tombe pas et on ne risque rien", _body.Y == height && _vitals.Health >= health);
        _body.Y -= 30;
        await Tap(Key.Escape);
        await Pause(1.2);
        Check("Échap passe la scène sans ouvrir le menu", !InScene && _hud.Visible && !Paused,
            $"scène={InScene} départ={_sceneStarted} temps={_scene?.Time} sortie={_scene?.Leaving} prêt={WorldReady} hud={_hud.Visible} pause={Paused}");
        _newArrival = true;
        await Pause(0.3);
        Check("elle ne se rejoue pas", !InScene);
        CelebrateBond("Essai", () => { });
        await Pause(0.3);
        await Tap(Key.Space);
        await Pause(1.2);
        Check("Espace passe aussi la scène", !InScene && _hud.Visible);
        _scenesAllowed = false;
    }

    private async Task TrialTurtle()
    {
        TestCompanion(Species.TortueMontagne, true);
        (_yaw, _pitch) = (0, 0);
        var eye = AimEye();
        var high = new BlockPos((int)Math.Floor(eye.X), (int)Math.Floor(eye.Y), (int)Math.Floor(eye.Z) - 3);
        Set(high, Block.Pierre);
        var aimed = Target() is { } hit && hit.Block.Equals(high);
        Check("sur la tortue, on vise depuis la selle", aimed && eye.Y - _body.Y > 6, $"haut={eye.Y - _body.Y:F1} {Aimed()}");
        Set(high, Block.Air);
        _body.Mount = null;
        _companion = null;
        await Pause(0.1);
    }

    private async Task TrialDoors()
    {
        // Un mur avec une porte au milieu.
        for (var x = -3; x <= 3; x++)
        for (var y = 1; y <= 3; y++) Set(Cell(x, y, -2), x == 0 && y < 3 ? Block.Air : Block.Pierre);
        Give(Block.PorteFermee);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        var door = Cell(0, 1, -2);
        Check("la porte se pose sur deux cases", Now(door) == Block.PorteFermee && Now(door.Offset(0, 1, 0)) == Block.PorteFermee, $"{Now(door)} / {Now(door.Offset(0, 1, 0))} {Aimed()}");
        await Aim(door);
        await RightClick();
        Check("clic droit ouvre la porte", Now(door) == Block.PorteOuverte && Now(door.Offset(0, 1, 0)) == Block.PorteOuverte, $"{Now(door)}");
        await Shot("porte-ouverte");
        (_yaw, _pitch) = (0, 0);
        await Hold(Act.Forward, 1.1);
        Check("on passe par la porte ouverte", _body.Z - _spot.Z < -1.5, $"z={_body.Z - _spot.Z:F1}");
        Place(_spot.X, _spot.Y + 1, _spot.Z);
        // Ouvert, le battant est plaqué contre le côté : c'est là qu'on le vise.
        foreach (var point in Probes(door.Offset(0, 1, 0)))
        {
            LookAtPoint(point);
            if (Target() is { } hit && hit.Block.Equals(door.Offset(0, 1, 0))) break;
        }
        await Pause(0.1);
        await RightClick();
        Check("clic droit referme (par le haut)", Now(door) == Block.PorteFermee, $"{Now(door)} {Aimed()}");
        (_yaw, _pitch) = (0, 0);
        await Hold(Act.Forward, 1.0);
        Check("porte fermée : on ne passe pas", _body.Z - _spot.Z > -1.2, $"z={_body.Z - _spot.Z:F1}");

        foreach (var piece in new[] { "Porte", "Trappe", "Volets", "Portillon" })
        {
            await Reset();
            var block = Kit.Find(0, piece).First;
            Give(block, 2);
            var at = Cell(0, 1, -2);
            await Aim(Cell(0, 0, -2), y: 1);
            await RightClick();
            var closed = Now(at);
            Check($"{Blocks.Get(block).Name} : se pose", closed != Block.Air, Aimed());
            if (closed == Block.Air) continue;
            Array.Clear(_bag.Slots);
            var height = piece == "Trappe" ? 0.08f : 0.5f;
            var target = piece == "Volets" ? new Vector3(0.06f, 0.5f, 0.5f) : new Vector3(0.5f, height, 0.5f);
            await Aim(at, target.X, target.Y, target.Z);
            await RightClick();
            var opened = Now(at);
            Check($"{Blocks.Get(block).Name} : s'ouvre", opened != closed && opened != Block.Air, $"{closed}→{opened} {Aimed()}");
            await Pause(0.4);
            await Shot($"ouvert-{piece}");
            // Ouvert, le battant a changé de place : on le vise là où il est.
            var again = false;
            foreach (var point in Probes(at))
            {
                LookAtPoint(point);
                if (Target() is not { } hit || !hit.Block.Equals(at)) continue;
                again = true;
                break;
            }
            await Pause(0.1);
            await RightClick();
            Check($"{Blocks.Get(block).Name} : se referme", again && Now(at) == closed, $"{Now(at)} {Aimed()}");
        }

        static IEnumerable<Vector3> Probes(BlockPos p)
        {
            foreach (var x in new[] { 0.5f, 0.08f, 0.92f })
            foreach (var y in new[] { 0.5f, 0.08f, 0.92f })
                yield return new Vector3(p.X + x, p.Y + y, p.Z + 0.5f);
        }
    }

    private async Task TrialLadder()
    {
        for (var x = -1; x <= 1; x++)
        for (var y = 1; y <= 5; y++) Set(Cell(x, y, -2), Block.Pierre);
        var ladder = Kit.Find(0, "Échelle").First;
        Give(ladder, 8);
        for (var y = 1; y <= 4; y++)
        {
            // Un barreau se vise de face, à sa hauteur (sinon celui du dessous gêne).
            Place(_spot.X, _spot.Y + y - 1, _spot.Z);
            _body.Flying = true;
            await Aim(Cell(0, y, -2), y: 0.5f, z: 1);
            await RightClick();
        }
        var rungs = Enumerable.Range(1, 4).Count(y => Now(Cell(0, y, -1)) != Block.Air);
        Check("l'échelle se pose sur le mur", rungs == 4, $"barreaux={rungs} {Aimed()}");
        Place(_spot.X, _spot.Y + 1, _spot.Z);
        (_yaw, _pitch) = (0, 0);
        await Hold(Act.Forward, 0.6);
        await Hold(Act.Jump, 1.4);
        Check("on grimpe à l'échelle", _body.Y - _spot.Y - 1 > 2, $"monté de {_body.Y - _spot.Y - 1:F1} z={_body.Z - _spot.Z:F1}");
        await Shot("echelle");
    }

    private async Task TrialChest()
    {
        var at = Cell(0, 1, -2);
        Give(Block.Coffre);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        Check("le coffre se pose", Blocks.IsChest(Now(at)), $"case={Now(at)}");
        Give(Items.Galette, 5);
        await Aim(at);
        await RightClick();
        Check("le coffre s'ouvre", _hud.PanelOpen && _chest == at);
        await ClickOn(BagCell(0));
        await Shot("coffre");
        Check("on y range", _world.ChestAt(at)?[0]?.Count == 5, Bagged());
        await ClickOn(Secret<List<SlotButton>>(Panel, "_chestSlots")[0]);
        Check("on en reprend", Have(Items.Galette) == 5, Bagged());
        await Tap(Key.Escape);
        Check("Échap ferme le coffre sans ouvrir le menu", !_hud.PanelOpen && !Paused, $"pause={Paused}");
    }

    private async Task TrialBed()
    {
        var at = Cell(0, 1, -2);
        var head = Cell(0, 1, -3);
        Give(Block.Lit);
        await Aim(Cell(0, 0, -2), y: 1);
        await RightClick();
        Check("le lit se pose sur deux blocs", Now(at) == Beds.Foot(0) && Now(head) == Beds.Head(0), $"pied={Now(at)} tête={Now(head)}");
        Check("il n'en coûte qu'un", Have((int)Block.Lit) == 0, Bagged());
        Array.Clear(_bag.Slots);
        Time = 0.35;
        await Aim(at, y: 0.2f);
        await RightClick();
        Check("de jour, le lit devient le point de retour sans coucher", _home == at && _bed is null && Math.Abs(Time - 0.35) < 0.02, $"retour={_home} heure={Time:F2}");
        Time = 0.8;
        await RightClick();
        await Pause(1);
        Check("la nuit, on s'allonge", _bed == at && _sleeper is not null && !_hands.Visible, $"lit={_bed} {Aimed()}");
        await Shot("lit-couche");
        await Pause(3);
        Check("seul, le matin vient et on se relève", _bed is null && Math.Abs(Time - 0.27) < 0.03, $"heure={Time:F2} lit={_bed}");
        Time = 0.8;
        await Aim(at, y: 0.2f);
        await RightClick();
        await Pause(0.3);
        _vitals.Hurt(2);
        await Pause(0.2);
        Check("un coup relève", _bed is null && Time > 0.7, $"lit={_bed} heure={Time:F2}");
        await RightClick();
        await Pause(0.3);
        await Hold(Act.Jump, 0.15);
        Check("sauter relève", _bed is null, $"lit={_bed}");

        Place(_spot.X + 5, _spot.Y + 1, _spot.Z + 5);
        Give(Block.Pierre, 12);
        _vitals.Hurt(100);
        await Pause(0.4);
        Check("évanoui, on revient au lit", Math.Abs(_body.X - at.X - 0.5) < 1.5 && Math.Abs(_body.Z - at.Z - 0.5) < 1.5, $"x={_body.X - _spot.X:F1} z={_body.Z - _spot.Z:F1}");
        Check("sans l'option du monde, le sac reste", Have((int)Block.Pierre) == 12 && _dropped.All.Count == 0, Bagged());
        Give(Items.Rappel, 2);
        Place(_spot.X + 5, _spot.Y + 1, _spot.Z + 5);
        await RightClick();
        Check("la pierre de rappel ramène au lit", Math.Abs(_body.X - at.X - 0.5) < 1.5 && Have(Items.Rappel) == 1, $"x={_body.X - _spot.X:F1}");

        Array.Clear(_bag.Slots);
        await Aim(head, y: 0.2f);
        await LeftClick(2.3);
        Check("casser une moitié retire tout le lit", Now(at) == Block.Air && Now(head) == Block.Air, $"pied={Now(at)} tête={Now(head)}");
        await Pause(1.5);
        Check("un seul lit revient", Have((int)Block.Lit) + _dropped.All.Where(d => d.Stack.Item == (int)Block.Lit).Sum(d => d.Stack.Count) == 1, Bagged());
    }

    private async Task<SlotButton?> Recipe(string search, int result)
    {
        var panel = Panel;
        await ClickOn(Secret<LineEdit>(panel, "_search"));
        await Type(search);
        await Pause(0.2);
        return Secret<GridContainer>(panel, "_results").GetChildren().OfType<SlotButton>()
            .FirstOrDefault(c => c.TooltipText.StartsWith(Items.Get(result).Name + "\n"));
    }

    private async Task Craft(string search, int result, Block station, string label)
    {
        await Reset();
        var at = Cell(0, 1, -2);
        if (station != Block.Air)
        {
            Give(station);
            await Aim(Cell(0, 0, -2), y: 1);
            await RightClick();
            Check($"{label} : le poste se pose", Now(at) != Block.Air, $"case={Now(at)}");
        }
        var recipe = Recipes.List.First(r => r.Result == result);
        var slot = 0;
        foreach (var (item, count) in recipe.Needs) Give(item, count, slot++);
        _bag.Discovered.UnionWith(recipe.Needs.Select(n => n.Item));
        await Tap(Act.Bag);
        Check($"{label} : E ouvre le sac", _hud.PanelOpen);
        var cell = await Recipe(search, result);
        Check($"{label} : la recette est trouvée", cell is not null);
        await ClickOn(cell);
        await ClickOn(ButtonNamed("Fabriquer"));
        Check($"{label} : on fabrique {ItemName(result)}", Have(result) >= recipe.Count, Bagged());
        await Shot($"fabriquer-{label}");
        await Tap(Act.Bag);
        Check($"{label} : E referme", !_hud.PanelOpen);
    }

    private async Task TrialFurnace() => await Craft("pain", Items.Pain, Block.Four, "four");

    private async Task TrialWorkbench()
    {
        await Craft("seau", Items.Seau, Block.Etabli, "etabli");
        await Craft("torche", (int)Block.Torche, Block.Air, "main");
        // Déplacer des piles à la souris.
        await Reset();
        Give(Items.Baton, 10);
        await Tap(Act.Bag);
        await ClickOn(BagCell(0));
        await ClickOn(BagCell(12));
        Check("clic puis clic : la pile change de case", _bag.Slots[12]?.Count == 10 && _bag.Slots[0] is null, Bagged());
        await ClickOn(BagCell(12), MouseButton.Right);
        await Shot("sac-moitie");
        await ClickOn(BagCell(13));
        Check("clic droit : la moitié", _bag.Slots[12]?.Count == 5 && _bag.Slots[13]?.Count == 5, Bagged());
        await Tap(Key.Escape);
    }

    private async Task TrialAltar()
    {
        var at = Cell(0, 1, -2);
        Set(at, Block.AutelDorrun);
        Give(Items.Baton);
        await Aim(at, y: 0.3f);
        await RightClick();
        Check("un bâton n'ouvre pas l'autel", !_hud.PanelOpen);
        var deity = Gods.Of(God.Dorrun);
        Give(Items.PiochePierre);
        var slot = 10;
        foreach (var offering in Enchants.Cost(God.Dorrun, 1)) Give(offering.Accepts[0], offering.Count, slot++);
        await RightClick();
        Check("l'autel s'ouvre avec une pioche", _hud.PanelOpen, Aimed());
        await Shot("autel");
        await ClickOn(ButtonNamed("Offrir"));
        Check("l'offrande enchante la pioche", _bag.Slots[0] is { Enchant: not 0 }, $"{_bag.Slots[0]}");
        await Shot("autel-apres");
        await ClickOn(ButtonNamed("Fermer"));
        Check("Fermer ferme l'autel", !_hud.PanelOpen && Pointer.Mode == Input.MouseModeEnum.Captured);
        await RightClick();
        await Tap(Key.Escape);
        Check("Échap ferme l'autel", !_hud.PanelOpen && !Paused, $"pause={Paused}");

        await Reset();
        Set(at, Block.Autel);
        await Aim(at, y: 0.3f);
        await RightClick();
        Check("l'autel des veilleurs apprend un don", _magic.Any, "aucun don");
        await Tap(Act.Magic);
        await Pause(0.3);
        await Shot("don");
    }

    private async Task TrialFarm()
    {
        var soil = Cell(0, 0, -2);
        Set(soil, Block.Herbe);
        Give(Items.Houe);
        await Aim(soil, y: 1);
        await RightClick();
        Check("la houe laboure", Now(soil) == Block.Labour, $"case={Now(soil)}");
        Give(Items.Arrosoir);
        await Aim(soil, y: 1);
        await RightClick();
        Check("l'arrosoir mouille", Now(soil) == Block.LabourHumide, $"case={Now(soil)} {Aimed()}");
        Give(Items.Graines, 2);
        await Aim(soil, y: 1);
        await RightClick();
        Check("on sème", Now(soil.Offset(0, 1, 0)) == Block.Pousse && Have(Items.Graines) == 1, $"case={Now(soil.Offset(0, 1, 0))} {Aimed()}");
        await Shot("culture");
        Set(soil.Offset(0, 1, 0), Block.BleMur);
        Array.Clear(_bag.Slots);
        await Mine(soil.Offset(0, 1, 0), 2);
        Check("le blé mûr se récolte", Have(Items.Ble) > 0, Bagged());
    }

    private async Task TrialNet()
    {
        for (var x = -1; x <= 1; x++)
        for (var z = -4; z <= -2; z++)
        {
            Set(Cell(x, 0, z), Block.Eau);
            Set(Cell(x, -1, z), Block.Pierre);
        }
        var carp = _wildlife.Add(Species.Carpe, _spot.X + 0.5, _spot.Y + 0.4, _spot.Z - 2.5);
        Give(Items.Filet);
        await Pause(0.1);
        for (var i = 0; i < 5 && Have(Items.Poisson) == 0; i++)
        {
            await AimAt(carp);
            await RightClick();
        }
        Check("le filet attrape la carpe", Have(Items.Poisson) > 0, $"{Bagged()} {Aimed()}");
        Check("le filet s'use", _bag.Slots[0] is { Wear: > 0 });
    }

    private async Task TrialGrapple()
    {
        for (var y = 1; y <= 7; y++)
        for (var x = -1; x <= 1; x++) Set(Cell(x, y, -8), Block.Pierre);
        Give(Items.Grappin);
        await Aim(Cell(0, 7, -8), z: 1);
        await RightClick();
        await Pause(1.5);
        Check("le grappin hisse jusqu'au bloc", _body.Y - _spot.Y > 4, $"hauteur={_body.Y - _spot.Y:F1} z={_body.Z - _spot.Z:F1}");
        await Shot("grappin");
        Check("le grappin s'use", _bag.Slots[0] is { Wear: > 0 });
        await Tap(Act.Jump);
    }

    private async Task TrialFlute()
    {
        Give(Items.Flute);
        (_yaw, _pitch) = (0, 0);
        await RightClick();
        await Pause(0.5);
        var notice = Secret<Label>(_hud, "_notice").Text;
        Check("la flûte répond", notice.Length > 0 && _bag.Slots[0] is { Wear: > 0 }, $"message={notice}");
        await Shot("flute");
    }

    private async Task TrialInterface()
    {
        await Tap(Act.Bag);
        Check("E ouvre le sac", _hud.PanelOpen && Pointer.Mode == Input.MouseModeEnum.Visible);
        await Tap(Key.Escape);
        Check("Échap ferme le sac", !_hud.PanelOpen && !Paused);
        await Tap(Key.M);
        Check("M ouvre la carte", _hud.MapOpen);
        SendButton(MouseButton.WheelDown, true);
        SendButton(MouseButton.WheelDown, false);
        await Pause(0.4);
        await Shot("carte");
        await Tap(Key.M);
        Check("M ferme la carte", !_hud.MapOpen);
        await Tap(Key.Enter);
        Check("Entrée ouvre la discussion", _hud.Chat.IsOpen);
        var x = _body.X;
        await Type("salut zqsd e");
        Check("écrire ne fait pas bouger ni ouvrir le sac", Math.Abs(_body.X - x) < 0.05 && !Find<InventoryPanel>(_hud).First().Visible);
        await Tap(Key.Enter);
        Check("Entrée envoie et ferme", !_hud.Chat.IsOpen);
        await Tap(Key.Enter);
        await Tap(Key.Escape);
        Check("Échap ferme la discussion sans menu", !_hud.Chat.IsOpen && !Paused, $"pause={Paused}");
        Check("la souris est reprise", Pointer.Mode == Input.MouseModeEnum.Captured);
        SendKey(Key.Tab, true);
        SendKey(Key.Tab, false);
        await Pause(0.3);
        await Shot("amis");
        await Tap(Act.Friends);
        await Tap(Key.Escape);
        Check("Échap ouvre le menu", Paused);
        await Shot("menu");
        await ClickOn(ButtonNamed("Reprendre") ?? ButtonNamed("Continuer"));
        Check("le bouton de reprise revient au jeu", !Paused);
        if (Paused) await Tap(Key.Escape);
        Give(Items.Baton, 5);
        await Tap(Key.Key2);
        Check("la touche 2 choisit la deuxième case", _slot == 1);
        SendButton(MouseButton.WheelUp, true);
        SendButton(MouseButton.WheelUp, false);
        await Pause(0.1);
        Check("la molette change d'objet", _slot == 0, $"case={_slot}");

        // Petite fenêtre : tout doit tenir.
        var window = GetWindow();
        var size = window.Size;
        foreach (var (w, h) in new[] { (800, 450), (800, 600), (1400, 600) })
        {
            window.Size = new Vector2I(w, h);
            await Pause(0.5);
            var tag = $"{w}x{h}";
            await Tap(Act.Bag);
            await Shot($"petit-sac-{tag}");
            var screen = GetViewport().GetVisibleRect();
            Check($"{tag} : le sac tient à l'écran", Find<PanelContainer>(Panel).Where(p => p.IsVisibleInTree()).All(p => screen.Encloses(p.GetGlobalRect())),
                string.Join(" ", Find<PanelContainer>(Panel).Where(p => p.IsVisibleInTree()).Select(p => p.GetGlobalRect().ToString())) + $" écran={screen.Size}");
            await Tap(Act.Bag);
            Set(Cell(0, 1, -2), Block.Coffre);
            await Aim(Cell(0, 1, -2));
            await RightClick();
            await Shot($"petit-coffre-{tag}");
            await Tap(Key.Escape);
            Set(Cell(0, 1, -2), Block.AutelDorrun);
            Give(Items.PiochePierre);
            await Aim(Cell(0, 1, -2), y: 0.3f);
            await RightClick();
            await Shot($"petit-autel-{tag}");
            var inside = Find<PanelContainer>(Find<AltarPanel>(_hud).First()).First(p => p.IsVisibleInTree());
            Check($"{tag} : l'autel tient à l'écran", screen.Encloses(inside.GetGlobalRect()), $"{inside.GetGlobalRect()} écran={screen.Size}");
            await Tap(Key.Escape);
            Set(Cell(0, 1, -2), Block.Air);
            await Tap(Key.Enter);
            await Shot($"petit-discussion-{tag}");
            await Tap(Key.Escape);
            await Tap(Key.M);
            await Shot($"petit-carte-{tag}");
            await Tap(Key.M);
        }
        window.Size = size;
        await Pause(0.5);
    }

    /// <summary>Les repères, à la souris et au clavier.</summary>
    private async Task ClickAt(Vector2 point)
    {
        var at = GetViewport().GetFinalTransform() * point;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Pause(0.05);
        SendButton(MouseButton.Left, true, at);
        await Pause(0.06);
        SendButton(MouseButton.Left, false, at);
        await Pause(0.3);
    }

    private async Task TrialWaypoints()
    {
        var map = Secret<TextureRect>(_mapScreen, "_map");
        LineEdit? Name() => Find<LineEdit>(_mapScreen).FirstOrDefault(l => l.IsVisibleInTree());

        await Tap(Key.M);
        await Pause(0.4);
        Check("M ouvre la carte et libère la souris", MapOpen && Pointer.Mode == Input.MouseModeEnum.Visible);
        var x = _body.X;
        await ClickAt(map.GetGlobalRect().Position + map.Size * new Vector2(0.75f, 0.3f));
        Check("cliquer sur la carte ouvre la saisie", Name() is { } l && l.HasFocus());
        await Type("Ma mine zqsd em");
        Check("écrire un nom ne fait ni bouger ni fermer", MapOpen && Math.Abs(_body.X - x) < 0.05 && !Find<InventoryPanel>(_hud).First().Visible);
        await Shot("repere-saisie");
        await ClickOn(Find<Button>(_mapScreen).First(b => b.Name == "Couleur5" && b.IsVisibleInTree()));
        await Tap(Key.Enter);
        Check("Entrée pose le repère", _waypoints.All is [{ Name: "Ma mine zqsd em", Color: 5 }],
            string.Join(" ", _waypoints.All.Select(w => $"{w.Name}/{w.Color}")));
        if (_waypoints.All.Count != 1) return;
        var point = _waypoints.All[0];
        Check("il est à l'endroit cliqué", point.X > _body.X + 20 && point.Z < _body.Z - 10, $"{point.X - _body.X:F0},{point.Z - _body.Z:F0}");

        await ClickOn(ButtonNamed("Suivre"));
        Check("Suivre suit ce repère", _waypoints.Target?.Id == point.Id);
        await Shot("repere-carte");
        await ClickOn(ButtonNamed("Renommer"));
        Name()!.Text = "Carrière";
        await Tap(Key.Enter);
        Check("Renommer change le nom", _waypoints.All[0].Name == "Carrière" && _waypoints.Target?.Name == "Carrière");
        Check("sans ami, Partager est grisé", ButtonNamed("Partager") is { Disabled: true });
        await ClickOn(ButtonNamed("Ne plus suivre"));
        Check("Ne plus suivre arrête la boussole", _waypoints.Target is null);
        await ClickOn(ButtonNamed("Suivre"));
        await ClickOn(ButtonNamed("Supprimer"));
        Check("supprimer demande confirmation", _waypoints.All.Count == 1 && ButtonNamed("Garder") is not null);
        await Tap(Key.Escape);
        Check("Échap annule sans fermer la carte", MapOpen && _waypoints.All.Count == 1 && !Paused);
        await Tap(Key.Escape);
        Check("Échap ferme la carte sans ouvrir le menu", !MapOpen && !Paused && Pointer.Mode == Input.MouseModeEnum.Captured);
        await Shot("repere-minicarte");

        await Tap(Act.Mark);
        await Pause(0.3);
        Check("B propose un repère ici, nom déjà rempli", MapOpen && Name() is { Text: "Repère 1" }, Name()?.Text ?? "pas de saisie");
        await Tap(Key.Enter);
        Check("Entrée le pose et referme la carte", !MapOpen && _waypoints.All.Count == 2 &&
            Math.Abs(_waypoints.All[1].X - _body.X) < 1 && Pointer.Mode == Input.MouseModeEnum.Captured);
        var again = WaypointBook.Load(System.IO.Path.Combine(_world.Storage!.Folder, "reperes.json"));
        Check("les repères sont enregistrés", again.All.Count == 2 && again.Target?.Name == "Carrière");

        await Tap(Key.M);
        await Pause(0.3);
        await ClickOn(Find<Button>(_mapScreen).First(b => b.IsVisibleInTree() && b.Text.Contains("Carrière")));
        await ClickOn(ButtonNamed("Supprimer"));
        await ClickOn(ButtonNamed("Supprimer"));
        Check("Supprimer confirmé l'enlève et arrête la boussole", _waypoints.All.Count == 1 && _waypoints.Target is null);
        var window = GetWindow();
        var size = window.Size;
        foreach (var (w, h) in new[] { (800, 450), (800, 600), (1400, 600) })
        {
            window.Size = new Vector2I(w, h);
            await Pause(0.5);
            var screen = GetViewport().GetVisibleRect();
            var panel = Find<PanelContainer>(_mapScreen).First();
            await Shot($"repere-{w}x{h}");
            Check($"{w}x{h} : la carte tient à l'écran", screen.Encloses(panel.GetGlobalRect()), $"{panel.GetGlobalRect()} écran={screen.Size}");
        }
        window.Size = size;
        await Pause(0.4);
        await Tap(Key.M);
        Check("M ferme la carte", !MapOpen);
    }

    /// <summary>Chaque objet en main, photographié puis rangé sur une planche.</summary>
    private async Task TrialHeld()
    {
        var items = Items.List.Where(i => i.Id >= Items.Baton && i.Id < Kit.FirstId).Select(i => i.Id)
            .Concat(new[] { Block.Torche, Block.Echafaudage, Block.Tonneau, Block.Panneau, Block.Cadre, Block.FeuDeCamp, Block.Gateau, Block.PousseArbre,
                Block.PorteFermee, Block.Lit, Block.Coffre, Block.Verre, Block.Pierre, Block.Lanterne, Block.HerbeLueur, Block.Coquillage }.Select(b => (int)b))
            .Concat([(int)Essentials.Painting(0, 0), (int)Essentials.Carpet(1), (int)Essentials.PlasterStair(2), (int)Essentials.PlasterSlab(4),
                (int)Kit.Find(0, "Trappe").First, (int)Kit.Find(0, "Échelle").First, (int)Kit.Find(0, "Volets").First, (int)Kit.Find(0, "Clôture").First])
            .Where(Items.IsKnown).ToList();
        (_yaw, _pitch) = (0, -0.1f);
        _hud.Visible = false;
        const int Columns = 8, TileW = 320, TileH = 240;
        var sheet = 0;
        for (var start = 0; start < items.Count; start += 32, sheet++)
        {
            var page = Image.CreateEmpty(Columns * TileW, 4 * TileH, false, Image.Format.Rgb8);
            for (var i = 0; i < 32 && start + i < items.Count; i++)
            {
                Give(items[start + i]);
                await Pause(0.45);
                RenderingServer.ForceDraw();
                var full = GetViewport().GetTexture().GetImage();
                full.Convert(Image.Format.Rgb8);
                // Le quart bas droit, là où se tient la main.
                var part = full.GetRegion(new Rect2I(full.GetWidth() / 2, full.GetHeight() / 3, full.GetWidth() / 2, full.GetHeight() * 2 / 3));
                part.Resize(TileW, TileH, Image.Interpolation.Bilinear);
                page.BlitRect(part, new Rect2I(0, 0, TileW, TileH), new Vector2I(i % Columns * TileW, i / Columns * TileH));
                GD.Print($"PLANCHE {sheet} case {i} : {ItemName(items[start + i])}");
            }
            page.SavePng($"{_trialShots}tenus{sheet}.png");
        }
        _hud.Visible = true;
        Check("objets photographiés en main", true);
    }
}
