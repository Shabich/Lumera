using Godot;
using Lumera.Core;
using Lumera.Core.Net;
using NVector3 = System.Numerics.Vector3;

namespace Lumera.Game;

/// <summary>Une partie en cours : joueur, caméra, ciel, casser et poser, sauvegarde.</summary>
public sealed partial class Game : Node3D
{
    private const float Reach = 6;
    private const double DayLength = 1200; // secondes pour un jour complet

    private readonly World _world;
    private readonly BlockMaterials _materials;
    private readonly PlayerBody _body = new();
    private readonly Camera3D _camera = new() { Fov = 75, Far = 1500 };
    public float Fov { set => _camera.Fov = _fov = value; }
    private bool _showFriends;
    /// <summary>Les touches choisies dans « Commandes ».</summary>
    public Bindings Keys { get; set; } = new();
    private bool Pressed(Act act) => !_hud.Chat.IsOpen && !Writing && Input.IsPhysicalKeyPressed((Key)Keys[act]);

    /// <summary>Le réglage « Premiers pas ».</summary>
    public bool ShowGuide { get; set; } = true;
    private bool Creative => _world.Generator.Options.Mode == GameMode.Creatif;
    /// <summary>1 = vitesse normale de la souris.</summary>
    public float MouseSpeed { get; set; } = 1;
    /// <summary>L'apparence du joueur (réglage « Look ») ; à donner une fois la partie ouverte.</summary>
    public int Appearance { set { _look = value; _hud.SetAppearance(value); } }
    private readonly Godot.Environment _environment = new()
    {
        BackgroundMode = Godot.Environment.BGMode.Sky,
        AmbientLightSource = Godot.Environment.AmbientSource.Color,
        ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
    };
    private readonly ShaderMaterial _skyMaterial = new() { Shader = GD.Load<Shader>("res://shaders/ciel.gdshader") };
    private readonly MeshInstance3D _outline;
    private WorldView _view = null!;
    private Hud _hud = null!;
    private float _yaw, _pitch = -0.1f;
    private double _sinceSave, _actionCooldown;
    private int _slot;

    private readonly Dictionary<int, CreatureView> _avatars = [];
    private readonly Dictionary<int, CreatureView> _animals = [];
    private readonly Wildlife _wildlife;
    private double _sinceShare;
    private double _sinceMove;
    private readonly DreamMerge _merge = new();
    public int Merged { get; private set; }
    private readonly Bag _bag = new();
    private BlockPos? _mining;
    private double _mined;
    private readonly Vitals _vitals = new();
    private ulong _lastSpace;
    private readonly Farming _farming = new(new Random());
    private double _sinceGrowth;
    private BlockPos? _chest, _home;
    private WorldMap _map = new();
    private double _sinceMap = 1;

    private string? MapFile => _world.Storage is { } s ? System.IO.Path.Combine(s.Folder, "map.bin") : null;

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
    private readonly Clouds _clouds;
    private readonly Hands _hands;
    private Color _handLight = Colors.White;
    private (double X, double Z) _previous;

    public Game(World world, BlockMaterials materials, int radius)
    {
        _world = world;
        _materials = materials;
        _view = new WorldView(world, materials, radius);
        _outline = BuildOutline();
        _clouds = new Clouds(world.Generator);
        _hands = new Hands(materials);
        _wildlife = new Wildlife(new Random(),
            new Livestock(world.Storage is { } s ? System.IO.Path.Combine(s.Folder, "animals.json") : null));
    }

    public override void _Ready()
    {
        _deck.Time = c => c == _walker.Body ? _walkerView?.Time ?? 0 : _animals.TryGetValue(c.Id, out var seen) ? seen.Time : 0;
        _hud = new Hud(_materials, _bag) { Near = NearStation, Cooked = Kindle, Enchanted = () => { _sounds.Play(Sound.Don); Did("enchant"); } };
        StartLegends();
        _view.ChunkLoaded += _farming.Scan;
        if (MapFile is { } file) _map = WorldMap.Load(file);
        _view.ChunkLoaded += _map.Update;
        _hud.ChestClicked = TakeFromChest;
        _hud.BagClicked = PutInChest;
        _hud.Thrown = ThrowFromSlot;
        AddChild(_view);
        AddChild(_clouds);
        AddChild(_merge);
        AddChild(_camera);
        _camera.AddChild(_hands);
        _camera.Near = 0.05f;
        AddChild(_outline);
        AddChild(_hud);
        StartWaypoints();
        _environment.GlowIntensity = 0.75f;
        _environment.GlowBloom = 0.03f;
        _environment.GlowHdrThreshold = 0.92f;
        _environment.Sky = new Sky { SkyMaterial = _skyMaterial, RadianceSize = Sky.RadianceSizeEnum.Size32 };
        AddChild(new WorldEnvironment { Environment = _environment });
        _camera.Current = true;

        var state = _world.Storage?.LoadPlayer();
        _bag.Load(state?.Bag);
        _vitals.Load(state?.Vitals);
        // On reprend à l'heure où l'on est parti.
        if (state?.Time is { } hour && double.IsFinite(hour)) Time = ((hour % 1) + 1) % 1;
        // Chez un ami, c'est l'heure de navigation de l'hôte qui compte, pas la nôtre.
        if (Arrival is null && state?.Sail is { } sail && double.IsFinite(sail)) _world.SailTime = sail;
        LoadBooty(state?.Booty);
        LoadDrops();
        LoadCarts();
        if (state?.Home is [var hx, var hy, var hz]) _home = new BlockPos(hx, hy, hz);
        if (Arrival is { } arrival)
        {
            (_body.X, _body.Y, _body.Z) = (arrival.X, arrival.Y, arrival.Z);
        }
        else if (state is { } saved)
        {
            (_body.X, _body.Y, _body.Z) = (saved.X, saved.Y, saved.Z);
            (_yaw, _pitch) = (saved.Yaw, saved.Pitch);
            _body.Cradle();
        }
        else
        {
            var spawn = _world.Generator.FindSpawn();
            (_body.X, _body.Y, _body.Z) = (spawn.X + 0.5, spawn.Y + 1, spawn.Z + 0.5);
        }
        _companion = CompanionData.Load(CompanionFile);
        LoadMagic();
        StartShrines(state?.Shrines);
        AddChild(_sounds);
        _hud.Select(_slot);
        StartChat();
        StartEssentials();
        StartCinematics(newArrival: state is null);
        _ = Fx;
    }

    public bool InventoryOpen => _hud.PanelOpen;

    public void ToggleInventory()
    {
        _hud.Traded = null;
        _chest = null;
        _hud.ShowChest(null);
        _hud.ShowOffers(null, null);
        // L'autel se ferme avec les mêmes touches que le sac.
        if (!_hud.CloseBarter() && !CloseAltar()) _hud.TogglePanel();
        Pointer.Mode = _hud.PanelOpen ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    /// <summary>Test : des armes, des outils et de quoi manger dans la barre du bas.</summary>
    public void GiveWeapons()
    {
        var bar = new[] { (Items.EpeeLunargent, 1), (Items.EpeePierre, 1), (Items.EpeeBois, 1), (Items.PiocheLunargent, 1),
            (Items.HachePierre, 1), (Items.ViandeCuite, 16), (Items.Baume, 8), ((int)Block.Lanterne, 32), ((int)Block.Planches, 64) };
        for (var i = 0; i < bar.Length; i++) _bag.Slots[i] = new Stack(bar[i].Item1, bar[i].Item2);
        // Des objets plus ou moins usés, pour voir la barre : presque neuf, à moitié, presque cassé.
        foreach (var (slot, used) in new[] { (1, 0.15), (2, 0.55), (3, 0.9), (4, 0.7) })
            _bag.Slots[slot] = _bag.Slots[slot]! with { Wear = (int)(used * Durability.MaxUses(_bag.Slots[slot]!.Item)) };
        _hud.Refresh();
    }

    /// <summary>Test : remplit le sac et ouvre l'inventaire.</summary>
    public void ShowTestInventory(bool wearables = false)
    {
        // --inventory=2 : toutes les pièces qui se portent, pour juger leurs icônes.
        if (wearables)
        {
            foreach (var item in ItemIcons.Items) _bag.Add(item, 1);
            _hud.TogglePanel();
            return;
        }
        foreach (var (item, count) in new[] { ((int)Block.Tronc, 12), ((int)Block.Pierre, 20), ((int)Block.AmbreBraise, 3),
                     (Items.PiocheBois, 1), (Items.Baton, 8), ((int)Block.Planches, 30), (Items.Houe, 1),
                     (Items.Graines, 6), (Items.Ble, 5), (Items.Galette, 2) })
            _bag.Add(item, count);
        _hud.TogglePanel();
    }

    /// <summary>Test : bâtit un petit jardin avec une porte, des vitres, un four et les cultures.</summary>
    /// <summary>Vitrine de test : toute une famille du catalogue, en gradins, devant le joueur.</summary>
    public void ShowKit(int family)
    {
        int x0 = (int)Math.Floor(_body.X) - 13, z0 = (int)Math.Floor(_body.Z) - 6, y = (int)Math.Floor(_body.Y) + 6;
        var floor = Blocks.List.First(b => b.Family == Kit.Families[family]).Id;
        for (var dx = -2; dx <= 28; dx++)
        for (var dz = -18; dz <= 6; dz++)
        {
            for (var h = 1; h <= 14; h++) Show(new BlockPos(x0 + dx, y + h, z0 + dz), Block.Air);
            Show(new BlockPos(x0 + dx, y, z0 + dz), Block.Planches);
        }
        var list = Blocks.List.Where(b => b.Family == Kit.Families[family] && b.Id == b.Item).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            int x = x0 + i % 13 * 2, row = i / 13, z = z0 - row * 2;
            // Les rangées du fond montent : tout reste visible.
            for (var h = 1; h <= row; h++)
            for (var k = 0; k < 2; k++) Show(new BlockPos(x + k, y + h, z), floor);
            var block = list[i].Id;
            Show(new BlockPos(x, y + row + 1, z), block);
        }
        _body.X = x0 + 12.5;
        _body.Z = z0 + 7.5;
        _body.Y = y + 7;
        _body.Flying = true;

        void Show(BlockPos p, Block b)
        {
            _world.SetBlock(p, b);
            _view.Refresh(p);
        }
    }

    public void BuildTestGarden()
    {
        int x0 = (int)Math.Floor(_body.X), z0 = (int)Math.Floor(_body.Z) - 6, y = (int)Math.Floor(_body.Y) - 1;
        for (var dx = -4; dx <= 4; dx++)
        for (var dz = -3; dz <= 2; dz++)
        {
            for (var h = 1; h <= 5; h++) Edit(new BlockPos(x0 + dx, y + h, z0 + dz), Block.Air);
            var ground = new BlockPos(x0 + dx, y, z0 + dz);
            _world.SetBlock(ground, Block.Terre);
            _view.Refresh(ground);
        }
        Block[] stages = [Block.Pousse, Block.BleJeune, Block.BleMur, Block.BleSauvage, Block.BuissonBaies];
        for (var i = 0; i < stages.Length; i++)
        {
            var soil = new BlockPos(x0 - 4 + i, y, z0 + 1);
            Edit(soil, Block.Labour);
            if (i % 2 == 0) Edit(soil, Block.LabourHumide);
            _world.SetBlock(soil.Offset(0, 1, 0), stages[i]);
            _view.Refresh(soil.Offset(0, 1, 0));
        }
        for (var dx = -3; dx <= 3; dx++)
        for (var h = 1; h <= 3; h++)
        {
            var wall = new BlockPos(x0 + dx, y + h, z0 - 2);
            if (dx == 0 && h < 3) Edit(wall, Block.PorteFermee);
            else Edit(wall, Math.Abs(dx) == 2 && h == 2 ? Block.Verre : Block.Planches);
        }
        Edit(new BlockPos(x0 + 3, y + 1, z0), Block.Four);
        Block[] furniture = [Block.Coffre, Block.Chaise, Block.Table, Block.Lit];
        for (var i = 0; i < furniture.Length; i++) Edit(new BlockPos(x0 - 3 + i, y + 1, z0 - 1), furniture[i]);
        for (var dx = -3; dx <= 3; dx++) Edit(new BlockPos(x0 + dx, y + 4, z0 - 2), Block.EscalierNord);
        Edit(new BlockPos(x0 - 4, y + 1, z0), Block.EscalierOuest);
        Edit(new BlockPos(x0 + 4, y + 1, z0), Block.Dalle);
        Edit(new BlockPos(x0 - 2, y + 1, z0 + 1), Block.Lanterne);
        Edit(new BlockPos(x0 + 3, y + 2, z0 - 1), Block.Lanterne);
        Edit(new BlockPos(x0 + 2, y + 1, z0 + 1), Block.Etabli);
    }

    /// <summary>Test : deux pelotins devant le joueur, nourris jusqu'à la naissance d'un petit.</summary>
    public void TestFarm()
    {
        _bag.Add(Items.Ble, 10);
        var y = _world.Generator.HeightAt((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z) - 4) + 1;
        var a = _wildlife.Add(Species.Pelotin, _body.X - 1, y, _body.Z - 4);
        var b = _wildlife.Add(Species.Pelotin, _body.X + 1, y, _body.Z - 4);
        foreach (var c in (Creature[])[a, b, a, b]) Touch(c);
    }

    /// <summary>Test : pose un coffre garni et l'ouvre.</summary>
    public void OpenTestChest()
    {
        var p = new BlockPos((int)Math.Floor(_body.X), (int)Math.Floor(_body.Y), (int)Math.Floor(_body.Z) - 3);
        Edit(p, Block.Coffre);
        _world.Deposit(p, (int)Block.Pierre, 90);
        _world.Deposit(p, Items.Galette, 4);
        _bag.Add((int)Block.Planches, 20);
        _bag.Add((int)Block.Dalle, 6);
        _bag.Add((int)Block.EscalierNord, 4);
        _bag.Add((int)Block.Table, 1);
        _bag.Add((int)Block.Chaise, 2);
        OpenChest(p);
        PutInChest(1);
        TakeFromChest(0);
    }

    /// <summary>Test : creuse ce qui est visé, comme un clic gauche maintenu.</summary>
    public void TestMine(double delta) => Mine(delta);

    private void OpenChest(BlockPos p)
    {
        if (_world.ChestAt(p) is not { } slots) return;
        _chest = p;
        _hud.Traded = null;
        (Session as ClientSession)?.OpenChest(p);
        _hud.ShowChest(slots);
        SwingChest(p);
        _hud.TogglePanel();
        Pointer.Mode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Chez un invité, c'est l'hôte qui sort les objets : deux joueurs ne prennent pas la même pile.</summary>
    private void TakeFromChest(int slot)
    {
        if (_chest is not { } p) return;
        if (Session is ClientSession client)
        {
            client.Take(p, slot);
            return;
        }
        if (_world.Withdraw(p, slot) is not { } stack) return;
        var lost = _bag.Add(stack.Item, stack.Count, stack.Wear, stack.Enchant);
        if (lost > 0) _world.Deposit(p, stack.Item, lost, stack.Wear, stack.Enchant);
        NoteChest(p, stack.Item, stack.Count - lost, stack.Wear, stack.Enchant);
    }

    private void PutInChest(int index)
    {
        if (_chest is not { } p || _bag.Slots[index] is not { } stack) return;
        _bag.Slots[index] = null;
        if (Session is ClientSession client)
        {
            NoteDeed(p.Chunk, stack.Item, -stack.Count, stack.Wear, stack.Enchant);
            client.Deposit(p, stack.Item, stack.Count, stack.Wear, stack.Enchant);
            _hud.Refresh();
            return;
        }
        var left = _world.Deposit(p, stack.Item, stack.Count, stack.Wear, stack.Enchant);
        if (left > 0) _bag.Slots[index] = stack with { Count = left };
        NoteChest(p, stack.Item, -(stack.Count - left), stack.Wear, stack.Enchant);
    }

    private void NoteChest(BlockPos p, int item, int delta, int wear, int enchant)
    {
        NoteDeed(p.Chunk, item, delta, wear, enchant);
        (Session as HostSession)?.LocalChest(p);
        _hud.Refresh();
    }

    private void Receive(int item, int count) => Receive(item, count, 0, 0);

    private void Receive(int item, int count, int wear, int enchant)
    {
        var lost = _bag.Add(item, count, wear, enchant);
        // Sac plein : retour dans le coffre ouvert, sinon mis de côté jusqu'à ce qu'il y ait de la place.
        if (lost > 0 && _chest is { } p && Session is ClientSession { Ended: null } client)
        {
            NoteDeed(p.Chunk, item, -lost, wear, enchant);
            client.Deposit(p, item, lost, wear, enchant);
        }
        else if (lost > 0)
        {
            _bag.Keep(item, lost, wear, enchant);
            _hud.Announce("Ton sac est plein : le reste t'attend, fais de la place.");
        }
        _hud.Refresh();
    }

    private void UpdateMap(ChunkPos pos)
    {
        if (_world.TryGet(pos, out var chunk)) _map.Update(chunk);
    }

    /// <summary>Applique un réglage graphique en cours de partie.</summary>
    public void Redraw() => _view.RedrawAll();

    private bool NearStation(Station station)
    {
        bool Wanted(Block? b) => station == Station.Furnace ? Blocks.IsFurnace(b) || b == Block.FeuDeCampAllume : b == Block.Etabli;
        int x = (int)Math.Floor(_body.X), y = (int)Math.Floor(_body.Y), z = (int)Math.Floor(_body.Z);
        for (var dy = -2; dy <= 3; dy++)
        for (var dz = -4; dz <= 4; dz++)
        for (var dx = -4; dx <= 4; dx++)
            if (Wanted(_world.Peek(new BlockPos(x + dx, y + dy, z + dz))))
                return true;
        return false;
    }

    /// <summary>Fait pousser les cultures ; chez un invité, c'est l'hôte qui s'en charge.</summary>
    private void Grow(double delta)
    {
        _sinceGrowth += delta;
        if (_sinceGrowth < 5 || Session is ClientSession) return;
        _sinceGrowth = 0;
        foreach (var p in _farming.Tick(_world))
        {
            _view.Refresh(p);
            (Session as HostSession)?.Grown(p);
        }
        // Un arbre sorti de terre : chacun de ses blocs est à montrer et à envoyer.
        foreach (var p in _farming.Trees)
        {
            _view.Refresh(p);
            Session?.LocalEdit(p, _world.GetBlock(p));
        }
        _farming.Trees.Clear();
    }

    /// <summary>Les parures du sac agissent sur le corps et sur la vie (chacun chez soi, invités compris).</summary>
    private void Wear()
    {
        var gear = Gear.Of(_bag.Slots);
        (_vitals.Gear, _body.Cape, _body.Boots) = (gear, gear.Cape, gear.Boots);
        (_body.Sail, _body.Leap) = (gear.Sail, gear.Leap);
        _body.Tireless = Creative;
        _worn = Worn.Of(gear);
        _hands.Wear(_worn.Chest);
    }

    /// <summary>Ce qu'on nous voit porter.</summary>
    private Worn _worn;

    private void Live(double delta)
    {
        Feel(delta);
        if (_body.LandingSpeed > 0)
        {
            var before = _vitals.Health;
            _vitals.Land(_body.LandingSpeed);
            if (_vitals.Health < before)
            {
                _sounds.Play(Sound.Choc);
                Ouch();
            }
        }
        var eye = new BlockPos((int)Math.Floor(_body.X), (int)Math.Floor(_body.Y + PlayerBody.EyeHeight), (int)Math.Floor(_body.Z));
        // À pied, seule la vraie course creuse l'appétit (pas quand on est essoufflé).
        var running = _body.Mount is null ? _body.Running : Pressed(Act.Run) && !_body.Flying;
        if (Under(0.2) == Block.FeuDeCampAllume && _vitals.Gear.LavaWard < 1)
        {
            _vitals.Burn(delta * 2);
            Ouch();
        }
        if (Fluids.IsLava(Under(0.3)) && _vitals.Gear.LavaWard < 1)
        {
            _vitals.Burn(delta * 7);
            Ouch();
        }
        if (_body.Mount is null && _body.Bitten(_world.Peek, out var plant))
        {
            _vitals.Hurt(delta * 3);
            // Les gueules claquent au rythme des coups ressentis.
            if (_view.Snap(plant)) _sounds.PlayAt(Sound.Claquement, Center(plant) + Vector3.Up);
            Ouch(Center(plant));
            if (_bite <= 0)
            {
                _bite = 1;
                _hud.Announce("Une plante-mâchoire te mord !");
            }
        }
        // Les monstres qui nous touchent blessent ; chacun le calcule chez soi.
        foreach (var animal in Session is ClientSession guest ? guest.Wild : _wildlife.All)
            // Les tireurs ne blessent qu'avec leurs boules (voir Volleys) ; les autres pas à travers un mur.
            if (!Creative && Wildlife.Assails(animal, _body.X, _body.Y, _body.Z, out var menace) && menace.Tactic != Tactic.Shoot &&
                Wildlife.Sees(_world.PeekAfloat, animal, _body.X, _body.Y, _body.Z))
            {
                var blocked = Guarding(animal.X, animal.Z);
                if (blocked) menace = Arms.Shielded(menace);
                Wildlife.Afflict(animal, menace, _vitals, _body, _world.PeekAfloat, delta);
                if (blocked) Parry();
                else Ouch(new Vector3((float)animal.X, (float)animal.Y, (float)animal.Z));
                if (menace.Steals && _plunder <= 0)
                {
                    _plunder = 6;
                    Plunder();
                }
            }
        Recover(delta);
        Volleys(delta);
        // Perché sur la tortue-montagne, on respire bien au-dessus de l'eau qu'elle traverse.
        var head = _body.Y + PlayerBody.EyeHeight + (Colossi.Tramples(_body.Mount) ? Saddles.Height(_body.Mount) : 0);
        var breathed = Colossi.Tramples(_body.Mount) ? new BlockPos(eye.X, (int)Math.Floor(head), eye.Z) : eye;
        _vitals.Update(delta, running, Fluids.Covers(_world.Peek(breathed), head), Saddles.Swims(_body.Mount));
        if (_vitals.Dead)
        {
            var spawn = _home ?? _world.Generator.FindSpawn();
            GetUp();
            _hands.StopEating();
            var lost = DropBag();
            LeaveEverything();
            (_body.X, _body.Y, _body.Z, _body.VelocityY) = (spawn.X + 0.5, spawn.Y + 1, spawn.Z + 0.5, 0);
            _vitals.Revive();
            _respite = Pvp.Revival;
            Session?.ReportFaint();
            _knock.Stop();
            _hud.Announce(lost ? "Tu t'es évanoui. Ton sac est resté là où tu es tombé : quinze minutes pour le reprendre."
                : "Tu t'es évanoui. Ton rêve te ramène à l'arrivée, sac intact.");
        }
    }

    private int Held => _bag.Slots[_slot]?.Item ?? 0;

    /// <summary>Une autre partie du même monde existe peut-être (voir <see cref="Relay.Provisional"/>).</summary>
    public Func<bool>? Provisional { get; set; }

    private bool _frozen;
    /// <summary>L'hôte change : on peut marcher et regarder, mais ne rien poser ni prendre.</summary>
    public bool Frozen
    {
        get => _frozen;
        set
        {
            if (value && !_frozen)
            {
                StopMining();
                LowerArms();
                if (_hud.PanelOpen && !Paused) ToggleInventory();
            }
            _frozen = value;
        }
    }

    public void StartSplit() => _bag.StartSplit();

    /// <summary>La partie continue avec une autre session : les autres veilleurs sont à redessiner.</summary>
    public void Rejoin(Session session)
    {
        // La nouvelle partie ne nous sait pas couchés.
        GetUp();
        foreach (var (id, avatar) in _avatars.ToArray())
        {
            avatar.QueueFree();
            ForgetOther(id);
        }
        _avatars.Clear();
        _seated.Clear();
        PassDrops(session);
        Join(session);
    }

    /// <summary>Note un geste sur un chunk, au cas où la fusion l'annulerait.</summary>
    private void NoteDeed(ChunkPos chunk, int item, int delta, int wear = 0, int enchant = 0)
    {
        if (delta == 0) return;
        if (Session is not { Connected: true }) _bag.Note(chunk, item, delta, wear, enchant);
        else if (Provisional?.Invoke() == true) _bag.NoteSplit(chunk, item, delta, wear, enchant);
    }

    public void Join(Session session)
    {
        Session = session;
        session.Farm = _wildlife.Farm;
        // Chez un ami, les chariots sont les siens.
        LeaveCart();
        if (session is ClientSession) _carts.Reset([]);
        session.Carts = _carts;
        foreach (var cart in _carts.All) cart.Rider = -1;
        session.Legends = _wildlife.Legends;
        if (session is HostSession host)
        {
            host.Interact = InteractFor;
            host.Drops = _dropped;
            host.Fire = (v, weapon, aim, charge, enchant) => _wildlife.Fire(new Presence(v.Id, v.X, v.Y, v.Z, v.Held), weapon, aim, charge, enchant);
        }
        (session as ClientSession)?.SendFarm();
        session.BlockChanged += p =>
        {
            _view.Refresh(p);
            UpdateMap(p.Chunk);
            SwingDoor(p);
            HearChime(p);
            if (_world.Peek(p) is { } sown && Farming.Watched(sown)) _farming.Watch(p);
            // Chez un ami, on ne voit que le bloc ouvert arriver : une pose ordinaire ne s'anime pas.
            if (_world.Peek(p) is { } now && Kit.SwingOf(now, _yaw) is { } opened && now != opened.Closed) SwingPanels(p, opened);
        };
        session.ChunkReplaced += OnMerged;
        JoinFluids(session);
        session.ChunkShared += _bag.Share;
        session.Received += Receive;
        if (session is HostSession hosting) hosting.Slept += () => Time = 0.27;
        if (session is ClientSession joined)
        {
            joined.Refused += Undo;
            joined.Grabbed += OnGrabbed;
            joined.Mined += Mined;
            joined.Withdrawn += (p, s) => NoteDeed(p.Chunk, s.Item, s.Count, s.Wear, s.Enchant);
        }
        session.Overruled += p =>
        {
            _bag.Overrule(p);
            _dropped.RemoveOrigin(p);
            _hud.Refresh();
        };
        session.ChestChanged += p => { if (p == _chest) _hud.Refresh(); };
        session.Notice += text => _hud.Announce(text);
        session.Chatted += _hud.Chat.Add;
        session.Struck += TakeBlow;
        session.Swung += id => { if (_avatars.TryGetValue(id, out var fighter)) fighter.Swing(); };
        session.WaypointShared += ReceiveWaypoint;
    }

    private void OnMerged(ChunkPos pos)
    {
        Merged++;
        // Notre version de ce chunk est abandonnée : ses effets sur le sac aussi.
        _bag.Revert(pos);
        _dropped.RemoveOrigin(pos);
        _hud.Refresh();
        _view.Reload(pos);
        UpdateMap(pos);
        if (_world.TryGet(pos, out var merged)) _farming.Scan(merged);
        // Un chunk ne change pas sous un joueur sans le replacer en lieu sûr.
        // À bord, c'est le navire qui nous tient : la colonne sous nos pieds n'est que de l'eau.
        if (_ships.Aboard is null && ChunkPos.Of((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z)) == pos)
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
            Session.Held = Held;
            Session.SetWorn(_worn.Code);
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
            ForgetOther(id);
        }
        foreach (var (id, other) in Session.Others)
        {
            var target = new Vector3((float)other.X, (float)other.Y, (float)other.Z);
            // Ses parures ont changé : on le redessine, à la même place.
            var changed = _avatars.TryGetValue(id, out var avatar) && _dressed.GetValueOrDefault(id) != other.Worn;
            if (changed) avatar!.QueueFree();
            if (avatar is null || changed)
            {
                var at = avatar?.Position ?? target;
                _dressed[id] = other.Worn;
                _avatars[id] = avatar = new CreatureView(Species.Veilleur, other.Name, id, other.Look, other.Worn);
                avatar.Position = at;
                AddChild(avatar);
            }
            avatar.Hold(Out(other.Held, id) || other.Bed is not null ? 0 : other.Held, _materials);
            avatar.Stance = other.Stance;
            // La hauteur de selle ajoutée à l'image précédente ne compte pas dans le déplacement.
            if (_seated.Remove(id, out var lift)) avatar.Position -= lift;
            if (other.Bed is { } couch)
            {
                (avatar.Swimming, avatar.Gliding, avatar.Seated) = (false, false, false);
                Recline(avatar, couch);
                avatar.Animate(Anim.Repos, delta);
                ShowOthersMounts(id, other, target, delta, false);
                continue;
            }
            if (avatar.Lying)
            {
                (avatar.Lying, avatar.Position) = (false, target);
            }
            var moving = avatar.Position.DistanceTo(target);
            (avatar.Swimming, avatar.Gliding) = Travel(other, moving);
            avatar.Animate(avatar.Gliding ? Anim.Vol : moving > 0.5f ? Anim.Fuite : moving > 0.05f ? Anim.Marche : Anim.Repos, delta);
            // Lisse le mouvement entre deux messages.
            avatar.Position = avatar.Position.Lerp(target, (float)Math.Min(1, delta * 12));
            avatar.Rotation = new Vector3(0, other.Yaw, 0);
            avatar.Seated = other.Mounting.Ride is not null;
            ShowOthersMounts(id, other, avatar.Position, delta, moving > 0.05f);
            // En selle : assis au-dessus de sa monture.
            if (other.Mounting.Ride is not null)
            {
                _seated[id] = new Vector3(0, Saddle(other.Mounting.Ride) - SeatDepth, 0) +
                    new Basis(Vector3.Up, other.Yaw) * new Vector3(0, 0, -(float)Saddles.Ahead(other.Mounting.Ride));
                avatar.Position += _seated[id];
            }
        }
    }

    private readonly Dictionary<int, Vector3> _seated = [];
    private readonly Dictionary<int, int> _dressed = [];
    private readonly Dictionary<int, (double Y, ulong At, bool Gliding)> _falls = [];

    /// <summary>
    /// Nage-t-il, plane-t-il ? On le lit dans le monde et dans sa descente, sans rien demander de plus :
    /// plané = loin du sol, avec une cape, en avançant et en tombant doucement.
    /// </summary>
    private (bool Swimming, bool Gliding) Travel(Veilleur other, float moving)
    {
        int x = (int)Math.Floor(other.X), y = (int)Math.Floor(other.Y), z = (int)Math.Floor(other.Z);
        Block? At(int dy) => _world.Peek(new BlockPos(x, y + dy, z));
        if (other.Mounting.Ride is not null) return (false, false);
        var swimming = At(0) is { } feet && Blocks.IsWater(feet) && At(1) is { } chest && Blocks.IsWater(chest);
        var now = Godot.Time.GetTicksMsec();
        var (was, at, gliding) = _falls.GetValueOrDefault(other.Id, (other.Y, now, false));
        if (now - at >= 200)
        {
            var speed = (was - other.Y) * 1000 / (now - at);
            var air = !swimming && At(-1) is { } under && !Blocks.IsSolid(under) && !Blocks.IsWater(under) &&
                At(-2) is { } deeper && !Blocks.IsSolid(deeper) && !Blocks.IsWater(deeper);
            gliding = air && Worn.From(other.Worn).Cape > 0 && speed > 1 && speed < Gear.GlideSpeed + 2.5 && moving > 0.05f;
            (was, at) = (other.Y, now);
        }
        _falls[other.Id] = (was, at, gliding);
        return (swimming, gliding);
    }

    /// <summary>Fait vivre les animaux (chez l'hôte ou seul) et les affiche.</summary>
    private void UpdateCreatures(double delta)
    {
        var night = Math.Sin((Time - 0.25) * Math.Tau) < -0.1;
        // Seul, le menu met les animaux en pause ; à plusieurs, ils continuent de vivre.
        if (Session is not ClientSession && (!Paused || Session is not null || _filming))
        {
            List<Presence> players = [new(0, _body.X, _body.Y, _body.Z, Held, _yaw)];
            if (Session is not null)
                players.AddRange(Session.Others.Values.Select(o => new Presence(o.Id, o.X, o.Y, o.Z, o.Held, o.Yaw)));
            _wildlife.Update(_world, players, night, delta);
        }
        // Avant la liste des animaux : une morte doit être racontée avant de disparaître.
        ShowBlows();
        UpdateArms(delta);
        if (Session is HostSession host && (_sinceShare += delta) >= 0.1)
        {
            _sinceShare = 0;
            host.ShareCreatures(_wildlife.All);
            host.ShareShots(_wildlife.Shots);
        }

        var all = Session is ClientSession client ? client.Wild : _wildlife.All;
        var seen = new HashSet<int>();
        foreach (var c in all)
        {
            seen.Add(c.Id);
            var target = new Vector3((float)c.X, (float)c.Y, (float)c.Z);
            if (!_animals.TryGetValue(c.Id, out var view))
            {
                if (c.Species == Species.GolemMontagne) _hud.Announce("Au loin, une montagne marche…");
                _animals[c.Id] = view = new CreatureView(c.Species, id: c.Id);
                view.Position = target;
                view.Rotation = new Vector3(0, c.Yaw, 0);
                AddChild(view);
            }
            var smooth = (float)Math.Min(1, delta * 10);
            view.Position = view.Position.Lerp(target, smooth);
            view.Rotation = new Vector3(0, Mathf.LerpAngle(view.Rotation.Y, c.Yaw, smooth), 0);
            if (Creatures.IsLegend(c.Species)) ShowLegend(c, view);
            var before = view.Time;
            view.Animate(c.Anim, delta, c.Young);
            if (c.Species == Species.Martelin) DwarfWork(view, c, before);
        }
        foreach (var id in _animals.Keys.Where(id => !seen.Contains(id)).ToArray())
        {
            _animals[id].QueueFree();
            _animals.Remove(id);
        }
        foreach (var (view, anim) in _zoo) view.Animate(anim, delta);
        ShowBossBar(all);
        UpdateCorpses(Paused && Session is null && !_filming ? 0 : delta);
    }

    public int AnimalCount => _animals.Count;

    /// <summary>La barre de vie du boss qu'on combat, s'il y en a un à portée.</summary>
    private void ShowBossBar(IEnumerable<Creature> all)
    {
        var boss = all.FirstOrDefault(c => Wildlife.Fighting(c) && Flat(c, _body.X, _body.Z) < (c.Species == Species.Dragon ? 80 * 80 : 40 * 40) && Math.Abs(c.Y - _body.Y) < 50);
        if (boss is null) _hud.SetBoss(null, 0, 0);
        else _hud.SetBoss(Creatures.Get(boss.Species).Name, boss.Vigor, Wildlife.BossPhase(boss.Vigor));
    }

    /// <summary>Le geste d'un invité, vérifié par l'hôte.</summary>
    private Interaction InteractFor(Veilleur player, int creatureId, int held)
    {
        if (creatureId == -1 && held == Items.Flute) return new(false, 0, 0, _wildlife.Call(player.X, player.Y, player.Z));
        var c = _wildlife.All.FirstOrDefault(c => c.Id == creatureId);
        // Un peu large : la baleine est grande, et l'invité la voit avec un léger retard.
        var reach = held == Wildlife.TameGesture ? 80 : c is not null && Creatures.IsLegend(c.Species) ? 20 : c?.Species == Species.Dragon ? 18 : 11;
        if (c is null || Math.Abs(c.X - player.X) > reach || Math.Abs(c.Z - player.Z) > reach) return new(false, 0, 0, "Elle s'est éloignée.", Refund: true);
        return _wildlife.Interact(creatureId, held, new(player.Id, player.X, player.Y, player.Z, held, player.Yaw));
    }

    /// <summary>L'animal visé, s'il est devant le bloc visé.</summary>
    private Creature? TargetCreature(float reach = Reach)
    {
        var eye = new Vector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        var direction = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        var best = reach;
        if (Target() is { } block)
            best = Math.Min(best, eye.DistanceTo(new Vector3(block.Block.X + 0.5f, block.Block.Y + 0.5f, block.Block.Z + 0.5f)));
        // Ni frapper ni parler à travers la coque d'un navire.
        if (ShipAhead() is { } hull) best = hull.Distance;
        Creature? found = null;
        IEnumerable<Creature> all = Session is ClientSession client ? client.Wild : _wildlife.All;
        // En selle, on ne vise pas d'autre animal ; à pied, son compagnon compte aussi.
        if (_body.Mount is not null) return null;
        if (_walker.Present) all = all.Append(_walker.Body);
        foreach (var c in all)
        {
            // On ne vise pas une montagne.
            if (c.Species == Species.GolemMontagne) continue;
            var (half, bottom, top) = Wildlife.Hitbox(c.Species);
            var scale = c.Young ? 0.6f : 1;
            var min = new Vector3((float)c.X - half * scale, (float)c.Y + bottom * scale, (float)c.Z - half * scale);
            var max = new Vector3((float)c.X + half * scale, (float)c.Y + top * scale, (float)c.Z + half * scale);
            if (RayBox(eye, direction, min, max) is not { } distance) continue;
            // Debout dans la baleine (sur son dos), on doit la regarder pour la toucher.
            if (c.Species == Species.Baleine && distance <= 0) continue;
            // Sur la carapace de la tortue, un bloc en main se pose : il faut la main vide ou sa friandise.
            if (c.Species == Species.TortueMontagne && distance <= 0 && Held != 0 && !Wildlife.Takes(c.Species, Held)) continue;
            // Sur le dos d'une légendaire, on ne la vise pas : la promenade ne la défie jamais.
            if (Creatures.IsLegend(c.Species) && (distance <= 0 || _deck.Riding == c.Id)) continue;
            if (distance < best) (best, found) = (distance, c);
        }
        return found;
    }

    /// <summary>Distance à laquelle le regard entre dans la boîte, ou null.</summary>
    private static float? RayBox(Vector3 from, Vector3 direction, Vector3 min, Vector3 max)
    {
        float near = 0, far = float.MaxValue;
        for (var axis = 0; axis < 3; axis++)
        {
            if (Math.Abs(direction[axis]) < 1e-6f)
            {
                if (from[axis] < min[axis] || from[axis] > max[axis]) return null;
                continue;
            }
            float a = (min[axis] - from[axis]) / direction[axis], b = (max[axis] - from[axis]) / direction[axis];
            near = Math.Max(near, Math.Min(a, b));
            far = Math.Min(far, Math.Max(a, b));
        }
        return near <= far ? near : null;
    }

    private void Touch(Creature creature)
    {
        var held = Held;
        if (held == 0 && Wildlife.CanCarry(creature.Species)) _ride = new Ride(creature.Id, creature.Species);
        // La brise d'une méduse rend léger un moment : chacun le vit chez soi.
        if (creature.Species == Species.Meduse) _weightless = WeightlessSeconds;
        // Chez un ami, l'offrande part du sac tout de suite ; elle revient si l'animal n'en a pas voulu.
        var offered = Wildlife.Takes(creature.Species, held);
        if (Session is ClientSession client)
        {
            if (offered) TakeOne();
            client.Interact(creature.Id, held);
            if (held == Items.Filet && creature.Species == Species.Carpe || held == Items.Cisailles && creature.Species == Species.Pelotin) WearHeld();
            return;
        }
        var netted = held == Items.Filet && creature.Species == Species.Carpe;
        var result = _wildlife.Interact(creature.Id, held, Myself);
        if (result.Consumed) TakeOne();
        if (netted && result.Item == Items.Poisson || held == Items.Cisailles && result.Item == Items.Duvet) WearHeld();
        Gather(result);
        (Session as HostSession)?.ShareFarm();
    }

    private void TakeOne()
    {
        if (Creative || _bag.Slots[_slot] is not { } stack) return;
        _bag.Slots[_slot] = stack.Count > 1 ? stack with { Count = stack.Count - 1 } : null;
        _hud.Refresh();
    }

    private readonly List<(CreatureView, Anim)> _zoo = [];

    /// <summary>Test : aligne chaque modèle devant le joueur, deux fois, dans la même animation.</summary>
    /// <summary>Test : un modèle de profil et de trois quarts face.</summary>
    public void ShowModel(Species species, Anim anim, float angle = 0, double away = 0, bool portrait = false)
    {
        if (species == Species.Dragon && portrait)
        {
            ShowDragonHead(anim, angle, (float)(away > 0 ? away : 16));
            return;
        }
        if (species == Species.Dragon)
        {
            ShowGreat(anim, angle, (float)(away > 0 ? away : 60));
            return;
        }
        var big = Creatures.IsLegend(species) ? 7f : species == Species.TortueMontagne ? 5.5f : Wildlife.IsBoss(species) ? 3f : 1;
        for (var i = 0; i < 2; i++)
        {
            var view = new CreatureView(species)
            {
                Position = new Vector3((float)_body.X + (i == 0 ? -2.4f : 2.2f) * big, (float)_body.Y + 2.4f - big * 0.9f, (float)_body.Z - 4.6f * big),
                Rotation = new Vector3(0, i == 0 ? Mathf.Pi / 2 : Mathf.Pi * 0.8f, 0),
            };
            _zoo.Add((view, anim));
            AddChild(view);
        }
    }

    /// <summary>
    /// Test : le grand dragon à « away » blocs, tourné de « angle » degrés (0 : de face), avec à côté
    /// une fée-dragon et un veilleur pour l'échelle.
    /// </summary>
    private void ShowGreat(Anim anim, float angle, float away)
    {
        var at = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z - away);
        var turn = Mathf.Pi + Mathf.DegToRad(angle);
        // En vol, plus haut : on voit les voiles par en dessous.
        var height = anim == Anim.Vol ? away * 0.3f : 0;
        foreach (var (species, side, near, motion) in (ReadOnlySpan<(Species, float, float, Anim)>)
                 [(Species.Dragon, 0, 0, anim), (Species.FeeDragon, -17, 14, anim == Anim.Vol ? Anim.Vol : Anim.Repos), (Species.Veilleur, -10, 17, Anim.Repos)])
        {
            var view = new CreatureView(species) { Position = at + new Vector3(side, species == Species.Veilleur ? 0 : height, near), Rotation = new Vector3(0, turn, 0) };
            _zoo.Add((view, motion));
            AddChild(view);
        }
    }

    /// <summary>Test : la tête du grand dragon à « away » blocs devant les yeux, tournée de « angle » degrés.</summary>
    private void ShowDragonHead(Anim anim, float angle, float away)
    {
        var turn = Mathf.Pi + Mathf.DegToRad(angle);
        // Le milieu de la tête dans le dessin du modèle (le museau vers -Z).
        var head = new Vector3(0, 23.6f, -15.5f).Rotated(Vector3.Up, turn);
        var eye = new Vector3((float)_body.X, (float)_body.Y + 1.6f, (float)_body.Z);
        var view = new CreatureView(Species.Dragon) { Position = eye + new Vector3(0, 0, -away) - head, Rotation = new Vector3(0, turn, 0) };
        AddChild(view);
        // Immobile, à un instant où le cou est bien droit, la gueule entrouverte pour voir les dents.
        view.Animate(anim, 0.334);
        view.OpenJaw(0.32f);
    }

    public void ShowPlate(int page, Anim anim)
    {
        // Seize espèces par planche, chacune ramenée à la taille de sa case (--planche=N).
        var models = Creatures.Models.Skip(page * 16).Take(16).ToList();
        for (var i = 0; i < models.Count; i++)
        {
            var points = models[i].Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).ToList();
            var low = points.Aggregate(System.Numerics.Vector3.Min);
            var size = points.Aggregate(System.Numerics.Vector3.Max) - low;
            var scale = Math.Min(2.3f / Math.Max(size.X, size.Z), 1.7f / size.Y);
            // La taille se règle sur un parent : la créature règle elle-même la sienne.
            var stand = new Node3D
            {
                Position = new Vector3((float)_body.X - 4.2f + i % 4 * 2.8f, (float)_body.Y + 4.2f - i / 4 * 1.95f, (float)_body.Z - 7),
                Rotation = new Vector3(0, Mathf.Pi * 0.72f, 0),
                Scale = Vector3.One * scale,
            };
            var view = new CreatureView(models[i].Species);
            stand.AddChild(view);
            _zoo.Add((view, anim));
            AddChild(stand);
            var name = new Label3D
            {
                Text = models[i].Name, FontSize = 26, PixelSize = 0.006f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
                Position = stand.Position + new Vector3(0, -0.12f, 0.3f),
            };
            AddChild(name);
        }
    }

    public void ShowZoo(Anim anim)
    {
        var y = (float)_body.Y + 3;
        foreach (var model in Creatures.Models)
        for (var i = 0; i < 2; i++)
        {
            var view = new CreatureView(model.Species, id: i * 3)
            {
                // Quatre espèces par rangée.
                Position = new Vector3((float)_body.X - 9 + (int)model.Species % 4 * 5f + i * 2.2f,
                    y + 1 - (int)model.Species / 4 * 2.8f, (float)_body.Z - 11),
                // De profil, puis de trois quarts face.
                Rotation = new Vector3(0, i == 0 ? Mathf.Pi / 2 : Mathf.Pi * 0.82f, 0),
            };
            _zoo.Add((view, anim));
            AddChild(view);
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
    public void GoTo(string xyz)
    {
        var p = xyz.Split(',').Select(v => double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        (_body.X, _body.Y, _body.Z, _body.Flying) = (p[0], p[1], p[2], true);
    }

    /// <summary>Film : la caméra avance droit devant et tourne un peu.</summary>
    public void Travel(double blocks, double turn)
    {
        if (_flight is not null)
        {
            _yaw += (float)turn * 0.6f;
            Fly(blocks / 2.2);
            return;
        }
        (_body.X, _body.Z) = (_body.X - Math.Sin(_yaw) * blocks, _body.Z - Math.Cos(_yaw) * blocks);
        _yaw += (float)turn;
    }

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
        // Seul, le menu arrête le temps ; à plusieurs, le monde continue pour les autres.
        var frozen = Paused && Session is null && !_filming;
        if (!frozen) Time = (Time + delta / DayLength) % 1;
        var p = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        if (Session is HostSession shared)
            _view.Guests = shared.Others.Values.Select(o => ChunkPos.Of((int)Math.Floor(o.X), (int)Math.Floor(o.Z))).ToArray();
        _view.Update(p);
        UpdateShips(frozen, delta);
        UpdateMoving(delta);
        UpdateBlazes(delta);
        UpdateHearths(delta);
        var lying = UpdateBed(delta, frozen);
        // Pendant une scène, le joueur reste à sa place : il ne tombe pas, ne se noie pas, rien ne le touche.
        if (InScene) StopMining();
        else if (!lying && !Paused && !_hud.PanelOpen && !Writing) Control(delta);
        else
        {
            StopMining();
            // Le sac ouvert, ou le menu à plusieurs : le corps continue de tomber et de sentir les coups.
            if (!frozen) Drift(delta);
        }
        UpdateSession(delta);
        UpdateFluids(delta);
        UpdateEssentials(delta);
        UpdateCreatures(delta);
        UpdateCompanion(delta);
        UpdateDrops(delta, frozen);
        UpdateCarts(delta, frozen);
        UpdateMagic(frozen ? 0 : delta);
        Wear();
        UpdateSounds(delta);
        DrawTrial();
        if (!frozen)
        {
            Grow(delta);
            Resonate(delta);
        }
        _hud.SetFriends(!_showFriends ? null
            : Session is null ? "Partie solo : ouvre-la aux amis depuis le menu."
            : Session.Others.Count == 0 ? "Aucun ami dans la partie." : string.Join("\n", Companions()));
        if (Creative) _vitals.Refill();
        _hud.SetVitals(_vitals);
        _hud.SetGlide(_body.GlideLeft);
        _hud.SetStamina(_body.Stamina);
        _hud.Creative = Creative;
        _hud.SetGuide(ShowGuide && !Creative ? Guide.Next(_bag.Discovered, _companion is not null) : null);
        DrawMaps(delta);
        UpdateProgress(delta);

        PlaceCamera();
        if (_bed is { } couch) WatchSleeper(couch, delta);
        _beacons.Update(_camera.Position);
        _view.AnimatePlants(frozen ? 0 : delta, _camera.Position, new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z));
        Jolt(delta);
        UpdateCinematic(delta);
        UpdateWeather(delta);
        // La main suit la marche, et s'éclaire comme le paysage.
        var moved = Math.Sqrt((_body.X - _previous.X) * (_body.X - _previous.X) + (_body.Z - _previous.Z) * (_body.Z - _previous.Z));
        _previous = (_body.X, _body.Z);
        _hands.Fov = _camera.Fov;
        _hands.Enchanted = _bag.Slots[_slot] is { Enchant: not 0 };
        _hands.Update(delta, Out(Held, MyId) ? 0 : Held, _body.OnGround && delta > 0 ? (float)(moved / delta) : 0, _handLight);
        UpdateSky();

        var hit = Target();
        _outline.Visible = hit is not null && !Paused && !_hud.PanelOpen && _bed is null && !InScene;
        if (hit is { } h) FrameTarget(h.Block);

        if (_bag.Reclaim()) _hud.Refresh();
        _sinceSave += delta;
        if (_sinceSave > 30) Save(background: true);

        _hud.SetDebug($"{Engine.GetFramesPerSecond()} images/s   x {_body.X:F0}  y {_body.Y:F0}  z {_body.Z:F0}" +
                      $"   sections {_view.SectionCount}{(_body.Flying ? "   (vol)" : "")}");
    }

    private void Drift(double delta)
    {
        if (_trial is not null || _ride is not null || _inCart is not null) return;
        _deck.Carry(_body, Walkables, _world.Peek);
        _ships.Step(_world, _body, new MoveInput(0, 0, false, false, false), delta);
        _deck.Settle(_body, Walkables, _world.Peek);
        Breathe();
        CatchFall(_world.PeekAfloat);
        Live(delta);
    }

    private void Control(double delta)
    {
        float Axis(Act negative, Act positive) => (Pressed(positive) ? 1 : 0) - (Pressed(negative) ? 1 : 0);

        // Touches lues par leur position : ZQSD sur un clavier français, WASD ailleurs.
        var side = Axis(Act.Left, Act.Right);
        var forward = Axis(Act.Back, Act.Forward);
        // En épreuve ou en balade, on ne casse plus rien : les fissures s'effacent.
        if (_trial is not null || _ride is not null) StopMining();
        if (_inCart is not null)
        {
            StopMining();
            CartControl(delta);
            return;
        }
        if (_trial is not null)
        {
            RideTrial(side, delta);
            return;
        }
        if (_ride is not null)
        {
            Travel(delta);
            return;
        }
        var sin = MathF.Sin(_yaw);
        var cos = MathF.Cos(_yaw);
        _deck.Carry(_body, Walkables, _world.Peek);
        // En vol ou à la nage sur une monture, on va là où vise le repère du milieu.
        var aimed = Saddles.Flies(_body.Mount) || Saddles.Swims(_body.Mount);
        var level = aimed && !_body.MountWalking ? forward * MathF.Cos(_pitch) : forward;
        _body.Facing = _yaw;
        _ships.Step(_world, _body, new MoveInput(
            cos * side - sin * level,
            -sin * side - cos * level,
            Pressed(Act.Jump),
            Pressed(Act.Run),
            Pressed(Act.Descend),
            aimed ? forward * MathF.Sin(_pitch) : 0), delta);
        _deck.Settle(_body, Walkables, _world.Peek);
        Breathe();
        CatchFall(_world.PeekAfloat);
        Live(delta);

        _actionCooldown -= delta;
        if (Frozen || Pointer.Mode != Input.MouseModeEnum.Captured)
        {
            LowerArms();
            return;
        }
        if (DragonAttack()) LowerArms();
        else if (ArmControl(delta)) StopAiming();
        else if (Input.IsMouseButtonPressed(MouseButton.Left))
        {
            _hands.Swing();
            Mine(delta);
        }
        else
        {
            StopMining();
            if (_actionCooldown <= 0 && Input.IsMouseButtonPressed(MouseButton.Right))
            {
                _hands.Swing();
                Use();
            }
        }
    }

    /// <summary>Pendant qu'on manie une arme, on ne creuse pas.</summary>
    private void StopAiming()
    {
        _mining = null;
        _mined = 0;
        _fxNode?.HideCracks();
    }

    private void StopMining()
    {
        _mining = null;
        _mined = 0;
        _knockSound = 0;
        _fxNode?.HideCracks();
        _hud.SetProgress(0);
    }

    /// <summary>Casser prend du temps : on garde le clic enfoncé sur le même bloc.</summary>
    private void Mine(double delta)
    {
        if (_actionCooldown <= 0 && Petrify()) return;
        if (HitCart()) return;
        if (HitFriend()) return;
        // On ne frappe pas un Martelin (et on ne creuse pas au travers).
        if (TargetCreature(Arms.ReachOf(Held)) is { Species: Species.Martelin })
        {
            StopMining();
            if (_actionCooldown > 0) return;
            _actionCooldown = 1;
            _hud.Announce("On ne lève pas la main sur un Martelin.");
            return;
        }
        // Devant une créature, le clic gauche frappe (les compagnons exceptés).
        if (!Out(Held, MyId) && TargetCreature(Arms.ReachOf(Held)) is { } prey && prey != _walker.Body && prey.Id != _ride?.CreatureId && Wildlife.CanBeStruck(prey))
        {
            StopMining();
            if (_actionCooldown > 0) return;
            _actionCooldown = Arms.CooldownOf(Held);
            ShowStrike(prey);
            ArmStrike(Held);
            Session?.Swing();
            Hit(prey);
            return;
        }
        if (Target() is not { } hit || _world.Peek(hit.Block) is not { } block || !Blocks.Get(block).Breakable)
        {
            StopMining();
            return;
        }
        if (_mining != hit.Block) (_mining, _mined) = (hit.Block, 0);
        _mined += delta;
        var needed = Creative ? 0.18 : Items.BreakSeconds(block, Held, _bag.Slots[_slot]?.Enchant ?? 0);
        _hud.SetProgress(_mined / needed);
        if (_mined < needed)
        {
            Chipping(hit, block, _mined / needed, delta);
            return;
        }

        var held = Held;
        StopMining();
        BreakBlock(hit.Block, held);
    }

    private void Hit(Creature monster)
    {
        if (Session is ClientSession client)
        {
            client.Interact(monster.Id, Wildlife.Strike(Held, Looting));
            Sap();
            if (Durability.Strikes(Held)) WearHeld();
            return;
        }
        var result = _wildlife.Interact(monster.Id, Wildlife.Strike(Held, Looting), Myself);
        Sap();
        if (Durability.Strikes(Held)) WearHeld();
        Gather(result);
        (Session as HostSession)?.ShareFarm();
    }

    /// <summary>« Sève douce » : le coup porté rend un peu de vie (avant que l'arme ne s'use).</summary>
    private void Sap() => _vitals.Heal(Enchants.Sap(_bag.Slots[_slot]?.Enchant ?? 0));

    /// <summary>Une utilisation de l'arme ou de l'outil en main ; en créatif, rien ne s'use.</summary>
    private void WearHeld()
    {
        if (Creative || _bag.Slots[_slot] is not { } stack || Durability.MaxUses(stack.Item) == 0) return;
        if (_bag.Wear(_slot))
        {
            _sounds.Play(Sound.Casser);
            _hud.Announce($"Objet brisé : {Items.Get(stack.Item).Name}.");
        }
        _hud.Refresh();
    }

    /// <summary>Ramasse ce que donne un geste, et l'annonce.</summary>
    private void Gather(Interaction result)
    {
        if (result.Count > 0) Receive(result.Item, result.Count);
        if (result.Loot is { } loot)
        {
            // Le butin tombe là où la créature est tombée ; en créatif, il va dans le sac comme avant.
            if (!Creative && result.At is { } at) _dropped.Loot(at, loot);
            else
                foreach (var (item, count) in loot) Receive(item, count);
        }
        if (result.Message is { } text) _hud.Announce(text);
    }

    /// <summary>Casse le bloc, ramasse ce qu'il donne (et la plante ou l'autre moitié de porte).</summary>
    private void BreakBlock(BlockPos pos, int held)
    {
        if (_world.Peek(pos) is not { } block) return;
        var above = pos.Offset(0, 1, 0);
        var plant = above.Y < WorldConst.Height && _world.Peek(above) is { } top && Blocks.Get(top).Shape == Shape.Cross
            ? (Block?)top : null;
        // « Main heureuse » se décide avant que l'outil ne s'use.
        var times = Harvests(pos, block, held);
        if (!Shed(pos, block, plant, held, times)) return;
        if (block == Block.Echafaudage) Collapse(pos);
        _sounds.PlayAt(Sound.Casser, new Vector3(pos.X + 0.5f, pos.Y + 0.5f, pos.Z + 0.5f));
        Shatter(pos, block);
        // Une herbe ou une fleur ne fatigue pas l'outil.
        if (held == Held && Durability.Strikes(held) && Blocks.Get(block).Shape != Shape.Cross) WearHeld();
        // L'autre moitié d'une porte du catalogue disparaît avec elle.
        if (Kit.DoorHalf(block) is { } dy && _world.Peek(pos.Offset(0, dy, 0)) is { } rest && Kit.DoorHalf(rest) == -dy)
            Edit(pos.Offset(0, dy, 0), Block.Air);
        // L'autre moitié d'un lit aussi ; chez un ami, c'est l'hôte qui la retire et nous le dit.
        if (Session is not ClientSession && Beds.Partner(_world.Peek, pos, block) is { } rest2) Edit(rest2, Block.Air);
        if (!Rules.IsDoor(block)) return;
        // Une porte fait deux blocs mais ne rend qu'un objet.
        var half = DoorPartner(pos);
        if (_world.Peek(half) is { } other && Rules.IsDoor(other)) Edit(half, Block.Air);
    }

    /// <summary>L'autre moitié d'une porte : on compte depuis le bas de la pile de portes.</summary>
    private BlockPos DoorPartner(BlockPos pos)
    {
        var under = 0;
        while (pos.Y - under - 1 >= 0 && _world.Peek(pos.Offset(0, -under - 1, 0)) is { } b && Rules.IsDoor(b)) under++;
        return pos.Offset(0, under % 2 == 0 ? 1 : -1, 0);
    }

    /// <summary>Applique un changement chez soi, l'affiche et le transmet.</summary>
    private bool Edit(BlockPos pos, Block block)
    {
        if (!_world.Place(pos, block)) return false;
        Session?.LocalEdit(pos, block);
        _view.Refresh(pos);
        UpdateMap(pos.Chunk);
        if (Farming.Watched(block)) _farming.Watch(pos);
        return true;
    }

    /// <summary>
    /// Casse un bloc et fait tomber ce qu'il donne ; en créatif on a déjà tout, rien ne tombe.
    /// Chez un invité, c'est l'hôte qui le fait tomber.
    /// </summary>
    private bool Shed(BlockPos pos, Block block, Block? plant, int held, int times)
    {
        if (Creative)
        {
            EmptyFrame(pos, block);
            return Edit(pos, Block.Air);
        }
        // Un cadre garni ne se casse pas tant qu'il montre quelque chose.
        Stack? framed = null;
        if (Essentials.IsFrame(block) && _world.ChestAt(pos) is { } slots) (framed, slots[0]) = (slots[0], null);
        if (!_world.Place(pos, Block.Air))
        {
            if (framed is not null) _world.Deposit(pos, framed.Item, framed.Count, framed.Wear, framed.Enchant);
            return false;
        }
        if (Session is ClientSession client) client.Harvest(pos, held, times > 1);
        else
        {
            Session?.LocalEdit(pos, Block.Air);
            _dropped.Spill(pos, block, plant, framed, held, times);
            Mined(pos, block, held);
        }
        _view.Refresh(pos);
        UpdateMap(pos.Chunk);
        return true;
    }

    private readonly Gestures _gestures = new();
    private static double Clock => Godot.Time.GetTicksMsec() / 1000.0;

    private void Use(BlockPos pos)
    {
        var item = _bag.Slots[_slot]?.Item;
        var creative = Creative;
        Spend(pos.Chunk);
        if (Session is ClientSession && !creative && item is { } used) _gestures.Note(pos, used, -1, Clock);
    }

    /// <summary>L'hôte a refusé : on rend ce qui a été posé, on reprend ce qui a été ramassé.</summary>
    private void Undo(BlockPos pos)
    {
        foreach (var (item, delta) in _gestures.Refuse(pos, Clock))
            if (delta > 0) _bag.Remove(item, delta);
            else _bag.Keep(item, -delta);
        _bag.Reclaim();
        _hud.Refresh();
    }

    private void Gain(ChunkPos chunk, int item, int count)
    {
        var lost = _bag.Add(item, count);
        if (lost > 0) _hud.Announce("Ton sac est plein.");
        if (count > lost) NoteDeed(chunk, item, count - lost);
        _hud.Refresh();
    }

    private void Spend(ChunkPos chunk)
    {
        if (Creative) return;
        var stack = _bag.Slots[_slot]!;
        _bag.Slots[_slot] = stack.Count > 1 ? stack with { Count = stack.Count - 1 } : null;
        NoteDeed(chunk, stack.Item, -1);
        _sounds.Play(Sound.Poser);
        _hud.Refresh();
    }

    /// <summary>Clic droit : manger, ouvrir une porte, labourer, arroser, semer ou poser.</summary>
    private void Use()
    {
        // Pas d'autre geste tant qu'on mange ou qu'on boit.
        if (_hands.Eating) return;
        _actionCooldown = 0.22;
        // L'autel passe avant tout : on y enchante aussi la flûte ou le grappin.
        if (UseAltar()) return;
        if (UseCart()) return;
        if (Held == Items.Flute)
        {
            _actionCooldown = 3;
            _sounds.Play(Sound.Sifflet);
            // Chez un ami, c'est l'hôte qui fait venir les bêtes.
            if (Session is ClientSession guest) guest.Interact(-1, Items.Flute);
            else _hud.Announce(_wildlife.Call(_body.X, _body.Y, _body.Z));
            WearHeld();
            return;
        }
        if (Held == Items.Grappin && _body.Mount is null)
        {
            Grapple();
            return;
        }
        if (Held == Items.LongueVue)
        {
            _zooming = true;
            return;
        }
        if (Held != 0 && TargetCreature() is null && UseTool()) return;
        if (Held == Items.Rappel)
        {
            var home = _home ?? _world.Generator.FindSpawn();
            LeaveEverything();
            (_body.X, _body.Y, _body.Z, _body.VelocityY) = (home.X + 0.5, home.Y + 0.5, home.Z + 0.5, 0);
            _bag.Slots[_slot] = _bag.Slots[_slot]!.Count > 1 ? _bag.Slots[_slot]! with { Count = _bag.Slots[_slot]!.Count - 1 } : null;
            _sounds.Play(Sound.Don);
            _hud.Announce("La pierre se brise : te voilà chez toi.");
            _hud.Refresh();
            _actionCooldown = 1;
            return;
        }
        // Le nectar se boit aussi quand on n'a pas faim, pour la sève.
        var sap = Held == Items.Nectar && _magic.Any && _magic.Sap < Magic.MaxSap - 1;
        // Ce qu'une créature attend lui est offert, même si l'on a faim.
        var feeding = TargetCreature() is { } guestOfHonour && Wildlife.Takes(guestOfHonour.Species, Held);
        if (!feeding && (_vitals.Eat(Held) || sap))
        {
            var item = Held;
            if (item == Items.Nectar) _magic.Drink();
            else _magic.Eat();
            _bag.Slots[_slot] = _bag.Slots[_slot]!.Count > 1 ? _bag.Slots[_slot]! with { Count = _bag.Slots[_slot]!.Count - 1 } : null;
            _hud.Refresh();
            Consume(item);
            return;
        }
        if (TargetCreature() is { } animal)
        {
            _actionCooldown = 0.6;
            if (animal == _walker.Body) Mount();
            else if (animal.Species == Species.Martelin) TalkDwarf(animal);
            else if (animal.Species is Species.Kitsa or Species.Neli or Species.Orune or Species.Airan) Talk(animal);
            else if (CompanionData.IsMount(animal.Species) &&
                     (Held == CompanionData.FavoriteFood(animal.Species) || !Wildlife.Homes.ContainsKey(animal.Species))) Offer(animal);
            else Touch(animal);
            return;
        }
        // Une baleine est trop grande pour être visée : il suffit d'être tout près, la main vide.
        if (Held == 0 && _body.Mount is null && Wild.FirstOrDefault(c => c.Species == Species.Baleine &&
                Math.Abs(c.X - _body.X) < 9 && Math.Abs(c.Z - _body.Z) < 9 && Math.Abs(c.Y + 3 - _body.Y) < 9) is { } whale)
        {
            _actionCooldown = 0.6;
            Touch(whale);
            return;
        }
        if (UseShip()) return;
        if (Target() is not { } hit || _world.Peek(hit.Block) is not { } target) return;
        // La houe et la pelle travaillent la terre à travers l'herbe et les fleurs qui la couvrent.
        if ((Held is Items.Houe or Items.PelleBois or Items.PellePierre or Items.PelleLunargent) && Rules.IsDecor(target) &&
            _world.Peek(hit.Block.Offset(0, -1, 0)) is { } under)
            (hit, target) = (hit with { Block = hit.Block.Offset(0, -1, 0), Previous = hit.Block }, under);
        var above = hit.Block.Offset(0, 1, 0);

        if (target == Block.Autel)
        {
            Learn(hit.Block);
            return;
        }
        if (Blocks.IsChest(target) && !Essentials.IsFrame(target))
        {
            OpenChest(hit.Block);
            return;
        }
        if (Beds.IsBed(target))
        {
            LieDown(hit.Block);
            return;
        }
        if (UseEssentialBlock(hit, target)) return;

        if (Resonance.Is(target) && Tune(hit.Block, target)) return;

        // La main vide, on souffle une lanterne ou on la rallume ; avec un bloc en main, on le pose contre elle.
        if (Held == 0 && target is Block.Lanterne or Block.LanterneEteinte)
        {
            Edit(hit.Block, target == Block.Lanterne ? Block.LanterneEteinte : Block.Lanterne);
            _sounds.Play(Sound.Poser);
            return;
        }

        // De même pour les lampes du catalogue : bougies, lampadaires, braseros, appliques, suspensions.
        if (Held == 0 && Kit.Switched(target) is { } lamp)
        {
            Edit(hit.Block, lamp);
            _sounds.Play(Sound.Poser);
            return;
        }

        if (Kit.SwingOf(target, _yaw) is { } swing)
        {
            var turned = target == swing.Closed ? swing.Open : swing.Closed;
            // Une porte : l'autre moitié suit.
            BlockPos? half = null;
            if (Kit.DoorHalf(target) is { } dy && _world.Peek(hit.Block.Offset(0, dy, 0)) is { } rest && Kit.DoorHalf(rest) == -dy)
                half = hit.Block.Offset(0, dy, 0);
            if (turned == swing.Closed && (_body.Overlaps(hit.Block) || half is { } h && _body.Overlaps(h))) return;
            Edit(hit.Block, turned);
            SwingPanels(hit.Block, swing);
            if (half is { } other && _world.Peek(other) is { } there && Kit.SwingOf(there, _yaw) is { } second)
            {
                Edit(other, turned == swing.Open ? second.Open : second.Closed);
                SwingPanels(other, second);
            }
            _sounds.Play(Sound.Poser);
        }
        else if (Rules.IsDoor(target))
        {
            var next = target == Block.PorteFermee ? Block.PorteOuverte : Block.PorteFermee;
            if (next == Block.PorteFermee && _body.Overlaps(hit.Block)) return;
            Edit(hit.Block, next);
            SwingDoor(hit.Block);
            var half = DoorPartner(hit.Block);
            if (_world.Peek(half) == target)
            {
                Edit(half, next);
                SwingDoor(half);
            }
        }
        else if (Held == Items.Houe && target is Block.Herbe or Block.Terre or Block.Mousse)
        {
            if (_world.Peek(above) is { } plant && Blocks.Get(plant).Shape == Shape.Cross) BreakBlock(above, 0);
            if (_world.Peek(above) == Block.Air && Edit(hit.Block, Block.Labour)) WearHeld();
        }
        else if (Held == Items.Arrosoir)
        {
            // On peut viser la terre ou la plante qui pousse dessus.
            var soil = target == Block.Labour ? hit.Block : hit.Block.Offset(0, -1, 0);
            if (_world.Peek(soil) == Block.Labour && Edit(soil, Block.LabourHumide)) WearHeld();
        }
        else if (Held == Items.Graines)
        {
            if (target is Block.Labour or Block.LabourHumide && Edit(above, Block.Pousse)) Use(above);
        }
        else if (_bag.Slots[_slot] is { } stack && Items.AsBlock(stack.Item) is { } block)
        {
            var pos = hit.Previous;
            if (Blocks.IsSolid(block) && _body.Overlaps(pos)) return;
            if (block == Block.EscalierNord) block = StairFacing();
            // Sous un plafond, ou dans la moitié haute d'un mur : la dalle monte, l'escalier se renverse.
            var upper = pos.Y < hit.Block.Y || pos.Y == hit.Block.Y && AimHeight(hit) > 0.5;
            block = Resonance.Oriented(Essentials.Oriented(Kit.Oriented(block, _yaw, upper), _yaw, upper), _yaw);
            if (Dwarves.Is(block))
                block = DwarvesPlacing.Oriented(block, _yaw, pos.Y < hit.Block.Y, _world.Peek, pos);
            var top = pos.Offset(0, 1, 0);
            var door = block == Block.PorteFermee;
            if (door && (_world.Peek(top) != Block.Air || _body.Overlaps(top))) return;
            var tall = Kit.DoorHalf(block) is not null;
            if (tall && (top.Y >= WorldConst.Height || _world.Peek(top) != Block.Air || _body.Overlaps(top))) return;
            if (block == Block.Lit)
            {
                PlaceBed(pos);
                return;
            }
            if (!Edit(pos, block)) return;
            _placed.Add(pos);
            // Les rails voisins se tournent vers le nouveau.
            if (Rails.IsTrack(block))
                foreach (var (beside, shape) in System.Linq.Enumerable.ToList(Rails.Reshaped(_world.Peek, pos)))
                    Edit(beside, shape);
            if (door) Edit(top, block);
            if (tall) Edit(top, (Block)((int)block + 4));
            Use(pos);
            // Un panneau qu'on vient de planter : on y écrit tout de suite.
            if (Essentials.IsSign(block)) WriteOn(pos);
        }
    }

    /// <summary>À quelle hauteur (0 à 1) le regard touche le côté du bloc visé.</summary>
    private double AimHeight(RayHit hit)
    {
        var d = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        return _body.Y + PlayerBody.EyeHeight + d.Y * hit.Distance - hit.Block.Y;
    }

    /// <summary>La marche haute de l'escalier est du côté vers lequel on regarde.</summary>
    private Block StairFacing()
    {
        double fx = -Math.Sin(_yaw), fz = -Math.Cos(_yaw);
        if (Math.Abs(fx) > Math.Abs(fz)) return fx > 0 ? Block.EscalierEst : Block.EscalierOuest;
        return fz > 0 ? Block.EscalierSud : Block.EscalierNord;
    }

    private const float GrappleReach = 32;

    private void Grapple()
    {
        _actionCooldown = 0.6;
        var eye = new NVector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        var d = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        // La liane ne traverse pas la coque (et ne s'accroche pas à un navire qui bouge).
        if (ShipAhead(GrappleReach) is not null)
        {
            _hud.Announce("La liane ne tient pas sur un navire.");
            return;
        }
        if (Raycast.Cast(_world.Peek, eye, new NVector3(d.X, d.Y, d.Z), GrappleReach) is not { } hit)
        {
            _hud.Announce("Trop loin : la liane n'accroche rien.");
            return;
        }
        // Sur le dessus du bloc s'il est libre, sinon contre sa face.
        var top = hit.Block.Offset(0, 1, 0);
        var at = _world.Peek(top) is { } above && !Blocks.IsSolid(above) ? top : hit.Previous;
        _body.Flying = false;
        _body.Hook(at.X + 0.5, at.Y + 0.05, at.Z + 0.5);
        _sounds.Play(Sound.Poser);
        WearHeld();
    }

    private RayHit? Target()
    {
        // La coque d'un navire cache ce qu'il y a derrière.
        if (ShipAhead() is not null) return null;
        var d = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        return Raycast.Cast(_world.Peek, AimEye(), new NVector3(d.X, d.Y, d.Z), Reach);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Paused || _hud.Chat.IsOpen || Writing) return;
        // Pendant la relève, seul le regard répond.
        if (Frozen && e is not InputEventMouseMotion) return;
        if (!_hud.PanelOpen && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter })
        {
            OpenChat();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e is InputEventKey { Pressed: true, Echo: false } bag && !MapOpen && Keys.Of((long)bag.PhysicalKeycode) == Act.Bag)
        {
            ToggleInventory();
            return;
        }
        if (e is InputEventKey { Pressed: true, Echo: false } mark && (!_hud.PanelOpen || MapOpen) && Keys.Of((long)mark.PhysicalKeycode) == Act.Mark)
        {
            // La lettre de cette touche ne doit pas tomber dans la saisie du nom.
            GetViewport().SetInputAsHandled();
            MarkHere();
            return;
        }
        // Dans le sac, la même touche jette l'objet que survole la souris.
        if (e is InputEventKey { Pressed: true, Echo: false } toss && Keys.Of((long)toss.PhysicalKeycode) == Act.Drop &&
            _hud.HoveredSlot is >= 0 and var hovered)
        {
            ThrowFromSlot(hovered, toss.CtrlPressed ? int.MaxValue : 1);
            return;
        }
        if (_hud.PanelOpen && !MapOpen) return;
        // M est à droite du L sur un clavier français, d'où les deux positions.
        if (e is InputEventKey { Pressed: true, Echo: false } map && (Keys.Of((long)map.PhysicalKeycode) == Act.Map ||
                map.PhysicalKeycode == Key.Semicolon && Keys[Act.Map] == (long)Key.M))
        {
            ToggleMap();
            return;
        }
        if (MapOpen) return;
        if (e is InputEventMouseMotion motion && Pointer.Mode == Input.MouseModeEnum.Captured)
        {
            _yaw -= motion.Relative.X * 0.0025f * MouseSpeed;
            _pitch = Math.Clamp(_pitch - motion.Relative.Y * 0.0025f * MouseSpeed, -1.55f, 1.55f);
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
            else if (code == Key.F3) _hud.ToggleDebug();
            else switch (Keys.Of((long)code))
            {
                case Act.Fly: ToggleFlight(); break;
                case Act.Jump when _body.Mount is null:
                    var now = Godot.Time.GetTicksMsec();
                    if (now - _lastSpace < 300)
                    {
                        ToggleFlight();
                        _lastSpace = 0;
                    }
                    else _lastSpace = now;
                    break;
                case Act.Friends: _showFriends = !_showFriends; break;
                case Act.Dismount when _ride is not null: Alight(); break;
                case Act.Dismount: Dismount(); break;
                case Act.Whistle: Whistle(); break;
                case Act.View: _behind = !_behind; break;
                case Act.Magic: Cast(); break;
                case Act.NextGift: _magic.Next(); break;
                // Avec Ctrl, toute la pile.
                case Act.Drop: ThrowFromSlot(_slot, key.CtrlPressed ? int.MaxValue : 1); break;
            }
        }
    }

    /// <summary>Les autres joueurs : nom, distance et direction.</summary>
    public IEnumerable<string> Companions()
    {
        if (Session is null) yield break;
        foreach (var other in Session.Others.Values.OrderBy(o => o.Name))
        {
            var (dx, dy, dz) = (other.X - _body.X, other.Y - _body.Y, other.Z - _body.Z);
            var height = dy > 6 ? ", plus haut" : dy < -6 ? ", plus bas" : "";
            yield return $"{Lumera.Core.Friends.Arrow(dx, dz, _yaw)}  {other.Name} — {Math.Sqrt(dx * dx + dz * dz):F0} blocs{height}";
        }
    }

    /// <summary>Test : avance vers l'est sans toucher aux commandes.</summary>
    public void TestRun(double blocks) => (_body.X, _body.Flying, _body.VelocityY) = (_body.X + blocks, true, 0);

    private void ToggleFlight()
    {
        // Retomber est toujours permis ; décoller, seulement là où on vole.
        if (_body.Flying || _world.Generator.CanFly) _body.ToggleFlight();
    }

    private void Select(int slot)
    {
        _slot = (slot + Bag.HotbarSize) % Bag.HotbarSize;
        _hands.StopEating();
        _hud.Select(_slot);
    }

    private float _haze, _blue;
    private double _bite;

    private void UpdateSky()
    {
        // 0 = nuit noire, 1 = plein jour.
        var sun = Math.Sin((Time - 0.25) * Math.Tau);
        var day = (float)Math.Clamp(sun * 3 + 0.5, 0, 1);
        var sky = new Color("151a3d").Lerp(new Color("8fc9ee"), day);
        var dusk = (float)Math.Clamp(1 - Math.Abs(sun) * 4, 0, 1);
        // Matin et soir : un horizon doré, franc.
        sky = sky.Lerp(new Color("f4a070"), dusk * 0.85f);
        // Sous l'averse, le ciel et la lumière se grisent, le lointain se rapproche.
        sky = sky.Lerp(new Color("20263f").Lerp(new Color("6d7f99"), day), _rain * 0.8f);
        // Dans les Pics, une brume bleu pâle.
        var inMist = _world.Generator.IsMist((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z));
        _haze = Mathf.MoveToward(_haze, inMist ? 1 : 0, (float)GetProcessDeltaTime() / 3);
        sky = sky.Lerp(new Color("2a3560").Lerp(new Color("c4dbea"), day), _haze * 0.5f);
        // Au-dessus des lacs, un bleu profond.
        var onLake = _world.Generator.IsLake((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z));
        _blue = Mathf.MoveToward(_blue, onLake ? 1 : 0, (float)GetProcessDeltaTime() / 3);
        sky = sky.Lerp(new Color("101a52").Lerp(new Color("5f8fe8"), day), _blue * 0.6f);
        // Dans les Forgefonds, l'air est chaud et chargé de poussière.
        var inCity = _world.Generator.DwarfCityAt(_body.X, _body.Y, _body.Z) is { } city && _body.Y < city.Floor + 60;
        _forge = Mathf.MoveToward(_forge, inCity ? 1 : 0, (float)GetProcessDeltaTime() / 2);
        UpdateDwarfAir(inCity);
        // Sous terre, ce qu'on ne voit pas n'est pas le ciel : le fond devient noir.
        var depth = _world.Generator.HeightAt((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z)) - 8 - _body.Y;
        var buried = (float)Math.Clamp(depth / 12, 0, 1);
        var (above, flat) = (sky.Lerp(new Color("07060f"), buried), buried);
        // Le talisman brille autour de soi : blocs, eau et créatures (la lumière des autres joueurs n'est pas dessinée).
        var glow = new Vector4((float)_body.X, (float)_body.Y + 1.2f, (float)_body.Z, _vitals.Gear.LightRadius);
        _materials.Set("talisman", glow);
        CreatureView.Light(new Color("5a64a0").Lerp(new Color("ffffff"), day), glow);
        BondGlow.Light(_companion?.Strength ?? 0, day, _sinceBond);

        var far = _view.Radius * 16f;
        var light = new Color("3d4680").Lerp(new Color("fff6e6"), day).Lerp(new Color("ffbe82"), dusk * 0.75f).Darkened(_rain * 0.22f);
        var (begin, end) = (far * (0.6f - 0.35f * _rain - 0.15f * _haze), far * 0.95f);
        if (_forge > 0)
        {
            (above, flat) = (above.Lerp(new Color("2b140a"), _forge), Math.Max(flat, _forge));
            sky = sky.Lerp(new Color("2b140a"), _forge);
            (begin, end) = (Mathf.Lerp(begin, 26, _forge), Mathf.Lerp(end, Math.Max(120, far * 0.95f), _forge));
        }
        if (HeadInWater)
        {
            // Sous l'eau, on ne voit ni loin ni le ciel.
            sky = new Color("061230").Lerp(new Color("1c5a8a"), day);
            (begin, end) = (2, 42);
            (above, flat) = (sky, 1);
        }
        _skyMaterial.SetShaderParameter("couleur", above);
        _skyMaterial.SetShaderParameter("uni", flat);
        _skyMaterial.SetShaderParameter("nuit", 1 - day);
        _skyMaterial.SetShaderParameter("soir", dusk * (1 - _rain) * (1 - flat));
        _skyMaterial.SetShaderParameter("couchant", Math.Cos((Time - 0.25) * Math.Tau) > 0 ? 1f : -1f);
        _skyMaterial.SetShaderParameter("pluie", _rain);
        // Le soleil se lève à l'est, passe au zénith un peu au sud et se couche à l'ouest ; la nuit, les lunes.
        var angle = (Time - 0.25) * Math.Tau;
        var sunward = new Vector3((float)Math.Cos(angle), (float)Math.Abs(Math.Sin(angle)) + 0.12f, 0.42f).Normalized();
        _materials.Set("soleil", sunward);
        _materials.Set("sous_eau", HeadInWater && _materials.Fine ? 1f : 0f);
        _skyMaterial.SetShaderParameter("soleil", sunward);
        UpdateShadows(angle);
        // Un léger halo autour de ce qui luit.
        _environment.GlowEnabled = _materials.Fine;
        _materials.Set("lumiere", light);
        _handLight = light.Darkened(flat * 0.45f);
        if (glow.W > 0) _handLight = new Color(Math.Max(_handLight.R, 0.9f), Math.Max(_handLight.G, 0.8f), Math.Max(_handLight.B, 0.65f));
        _materials.Set("brume", sky);
        _materials.Set("nuit", 1 - day);
        _materials.Set("brume_debut", begin);
        _materials.Set("brume_fin", end);
        // Les géants se découpent bien au-delà du monde affiché.
        CreatureView.Haze(sky, far * 0.6f, Math.Max(320, far * 2.2f));
        // En qualité basse, seuls les nuages peints du ciel restent.
        _clouds.Update(GetProcessDeltaTime(), _camera.GlobalPosition, day, _rain, sky,
            buried > 0.5f || HeadInWater || !_materials.Fine, !Paused);
        UpdateSun(sunward, day, dusk, buried);
    }

    private readonly GiantDeck _deck = new();

    /// <summary>Les bêtes qui peuvent porter le joueur : les sauvages, et son propre compagnon (une tortue se gravit aussi).</summary>
    private IEnumerable<Creature> Walkables => _walker.Present ? Wild.Append(_walker.Body) : Wild;

    /// <summary>Le cadre de visée épouse ce qu'on vise : petit autour d'une torche, plat sur un tapis.</summary>
    private void FrameTarget(BlockPos p)
    {
        Vector3 low = Vector3.Zero, high = Vector3.One;
        if (_world.Peek(p) is { } block)
        {
            var boxes = Raycast.Targets(_world.Peek, p, block).ToList();
            if (boxes.Count > 0)
            {
                low = new(boxes.Min(b => b.X0), boxes.Min(b => b.Y0), boxes.Min(b => b.Z0));
                high = new(boxes.Max(b => b.X1), boxes.Max(b => b.Y1), boxes.Max(b => b.Z1));
            }
        }
        _outline.Position = new Vector3(p.X, p.Y, p.Z) + low;
        _outline.Scale = high - low;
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

    private Task _writing = Task.CompletedTask;

    /// <summary>En jeu, l'écriture sur le disque se fait à côté pour ne pas figer l'image ; en quittant, tout de suite.</summary>
    public void Save(bool background = false)
    {
        // La précédente d'abord : deux écritures du même fichier ne se croisent jamais.
        try { _writing.Wait(); }
        catch (AggregateException e) { GD.PushError($"Sauvegarde impossible : {e.InnerException?.Message}"); }
        _writing = Task.CompletedTask;
        _sinceSave = 0;
        SaveProfile();
        try
        {
            if (background) _world.SaveLater();
            else _world.Save();
            var drops = SaveDrops();
            var carts = SaveCarts();
            var state = new PlayerState(_body.X, _body.Y, _body.Z, _yaw, _pitch, _bag.Save(), _vitals.Save(),
                _home is { } h ? [h.X, h.Y, h.Z] : null, Time, _world.SailTime, SaveBooty(), SaveShrines());
            var storage = _world.Storage;
            var map = MapFile is { } file && _map.Changed ? _map.SaveLater(file) : null;
            void Write()
            {
                storage?.SavePlayer(state);
                if (drops is not null) storage?.SaveDrops(drops);
                if (carts is not null) storage?.SaveCarts(carts);
                map?.Invoke();
            }
            if (background) _writing = Task.Run(Write);
            else Write();
        }
        catch (IOException e)
        {
            GD.PushError($"Sauvegarde impossible : {e.Message}");
        }
    }
}
