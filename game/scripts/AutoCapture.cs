using Godot;

namespace Lumera.Game;

/// <summary>
/// Test automatique : charge un monde, attend que tout soit affiché, mesure les images par seconde,
/// enregistre une capture d'écran et quitte.
/// À deux : ajouter --host=CODE pour l'un, --join=127.0.0.1 --code=CODE pour l'autre.
/// Exemple : godot --path game -- --capture=/chemin/image.png --seed=1 --time=0.3
/// </summary>
public sealed partial class AutoCapture : Node
{
    public sealed record Options(
        string Capture, string World, long Seed, int Radius, double Time, float Yaw, float Pitch, double? Height, bool Menu, bool Build,
        string? Host, string? Join, string? Code, double Wait, double Back, bool Effect, bool Inventory, bool Dig, bool Garden, bool Chest, bool Friends, bool Map, bool Settings, string? Zoo, bool Alive, bool Farm, string? Ride, string? Whistle, bool Profile, string? Trial, string? Magic, bool Altar, int Jungle, int Canyon, string? At, int Village, bool Talk, bool Rain, int Mist, string? Model, int Lake, string? Farewell, int Island, string? People, int Kit, bool Moving, int Held, int Friend, bool Photo, bool Controls, bool Invite, bool Sea, bool Whale, bool Facings, bool Echos, bool Worlds, bool NewWorld, bool Creative, bool Skin, double Run, int FullScreen)
    {
        /// <summary>--lien=1 à 5 : la force du lien du compagnon d'essai ; --eclair=1 : l'éclair de sa création.</summary>
        public int Bond { get; init; } = 1;
        public bool BondFlash { get; init; }
        /// <summary>--profil=Espece : le compagnon lié, de profil à --loin blocs.</summary>
        public string? Profiled { get; init; }
        public double Away { get; init; }
        /// <summary>--planche=N : seize espèces à la fois, à la même échelle de case.</summary>
        public int Plate { get; init; } = -1;
        public double? Golem { get; init; }
        /// <summary>--legende=N --angle --loin --haut --eveil : une légendaire dans son antre.</summary>
        public int? Legend { get; init; }
        public float Waking { get; init; }
        public double High { get; init; }
        public bool Sky { get; init; }
        /// <summary>Dossier des images d'un film, et leur nombre.</summary>
        public string? Film { get; init; }
        public string? Flight { get; init; }
        public int FilmFrames { get; init; }

        /// <summary>--navire=N : devant le navire le plus proche du départ (1 : sur son pont).</summary>
        public int Ship { get; init; }
        /// <summary>--reperes=1 : des repères d'exemple (face au suivi), 2 : la carte ouverte, 3 : arrivé près, 4 : la saisie d'un nom.</summary>
        public int Waypoints { get; init; }
        /// <summary>--chat=1 : des messages d'exemple dans la discussion ; --chat=2 : la saisie ouverte.</summary>
        public int Chat { get; init; }
        /// <summary>--plante=D : une plante-mâchoire à D blocs devant, sur un sol de mousse.</summary>
        public double Plant { get; init; }
        /// <summary>--sanctuaire=D : à D blocs d'un sanctuaire, tourné vers lui (négatif : dedans).</summary>
        public double? Shrine { get; init; }
        public float? ShrinePitch { get; init; }
        /// <summary>--dieu=Dorrun, Yshael, Oume ou Seil : de quelle divinité il s'agit (sanctuaire, vue, autel, offrandes).</summary>
        public Lumera.Core.God God { get; init; }
        /// <summary>--vue=x,y,z,cap,inclinaison : un point de vue précis autour du sanctuaire.</summary>
        public string? ShrineView { get; init; }
        /// <summary>--plantes=N : en plus, un bosquet de N plantes-mâchoires (pour mesurer).</summary>
        public int Grove { get; init; }
        /// <summary>--armes=1 : remplit la barre d'armes et d'objets.</summary>
        public bool Weapons { get; init; }
        /// <summary>--autel=1 : ouvre l'autel de la divinité (--dieu) avec de quoi faire une offrande.</summary>
        public bool Offering { get; init; }
        /// <summary>--offrandes=1 : met de quoi faire les offrandes dans le sac.</summary>
        public bool Offerings { get; init; }
        /// <summary>--genre=Marchand, Peche ou Pirate : quel navire aller voir.</summary>
        public Lumera.Core.ShipKind? Kind { get; init; }
        /// <summary>--ombres=0, 1 ou 2 : force le réglage des ombres pour ce test, sans l'enregistrer.</summary>
        public int Shadows { get; init; } = -1;
        /// <summary>--mort=Espece,Espece : des créatures devant le joueur, vaincues --age secondes avant la capture.</summary>
        public string? Deaths { get; init; }
        public double Age { get; init; }
        /// <summary>--attaque=Espece,Espece : des tireurs devant le joueur, frappés une fois ; la capture les montre en pleine attaque.</summary>
        public string? Shooters { get; init; }
        /// <summary>--essentiels=1 (exposition) ou 2 (blocs teints), avec les nouveaux objets dans le sac.</summary>
        public int Essentials { get; init; }
        /// <summary>--parure=N : veilleurs habillés de la tenue N (0 : les quatre) ; --angle=degrés ; --allure=marche, course, vol ou nage ; --peau=apparence.</summary>
        public int? Wardrobe { get; init; }
        public float Angle { get; init; }
        public string Gait { get; init; } = "repos";
        public int Figure { get; init; }
        /// <summary>--arme=N : l'arme numéro N en main ; --pose=1 (bandée) ou 2 (pavois levé).</summary>
        public int? Arm { get; init; }
        public int Pose { get; init; }
        /// <summary>--amiarme=N : un ami qui tient l'arme N, dans la posture --pose.</summary>
        public int? FriendArm { get; init; }
        /// <summary>--tir=1 : tire une fois juste avant la capture.</summary>
        public bool Fire { get; init; }
        /// <summary>--arsenal=1 : tout l'arsenal dans le sac.</summary>
        public bool Arsenal { get; init; }
        /// <summary>--essais=1 : le jeu s'essaie tout seul (voir GameEssais.cs) ; ou une liste d'essais.</summary>
        public string? Trials { get; init; }
        public string? Abysses { get; init; }
        /// <summary>--inventory=2 : le sac rempli de toutes les pièces qui se portent.</summary>
        public bool Wearables { get; init; }
        /// <summary>--succes=1 : quelques succès pour voir la barre et les annonces ; 2 : l'écran des succès.</summary>
        public int Progress { get; init; }
        /// <summary>--cinematique=arrivee, lien ou sanctuaire : joue la scène ; la capture est prise après --wait secondes.</summary>
        public string? Cinematic { get; init; }
        /// <summary>--etal=N : ouvre le marchandage (1 minerais, 2 outils, 3 lampes, 4 vivres).</summary>
        public int Stall { get; init; }
        /// <summary>--chariot=1 : pose une voie et un chariot devant soi ; 2 : monte en plus dans un chariot.</summary>
        public int Cart { get; init; }
        /// <summary>--nains=Repos, Marche, Travail… : les treize Martelins en rang devant le joueur.</summary>
        public string? Dwarves { get; init; }
    }

    /// <summary>--portrait=1 : avec --model=Dragon, la tête seule vue de près.</summary>
    private static bool Portrait;

    public static Options? Parse(string[] args)
    {
        var map = args.Select(a => a.TrimStart('-').Split('=', 2)).Where(p => p.Length == 2)
            .ToDictionary(p => p[0], p => p[1]);
        // « --visite » : le même placement, mais on garde la main (pas de capture, le jeu reste ouvert).
        if (!map.TryGetValue("capture", out var capture))
        {
            if (!map.ContainsKey("visite")) return null;
            capture = "";
        }
        // --tete=1 à 4 : une autre tête pour le grand dragon.
        if (map.TryGetValue("tete", out var head)) Lumera.Core.Creatures.DragonHead = int.Parse(head);
        Portrait = map.ContainsKey("portrait");
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        double Number(string key, double fallback) => map.TryGetValue(key, out var v) ? double.Parse(v, inv) : fallback;
        return new Options(capture, map.GetValueOrDefault("world", "test"), (long)Number("seed", 1),
            (int)Number("radius", 8), Number("time", 0.3), (float)Number("yaw", 0), (float)Number("pitch", -0.2),
            map.ContainsKey("height") ? Number("height", 0) : null, map.ContainsKey("menu"), map.ContainsKey("build"),
            map.GetValueOrDefault("host"), map.GetValueOrDefault("join"), map.GetValueOrDefault("code"), Number("wait", 4),
            Number("back", map.ContainsKey("join") ? 4 : 0), map.ContainsKey("effect"), map.ContainsKey("inventory"), map.ContainsKey("dig"), map.ContainsKey("garden"), map.ContainsKey("chest"), map.ContainsKey("friends"), map.ContainsKey("map"), map.ContainsKey("options"), map.GetValueOrDefault("zoo"), map.ContainsKey("alive"), map.ContainsKey("farm"), map.GetValueOrDefault("ride"), map.GetValueOrDefault("whistle"), map.ContainsKey("profile"), map.GetValueOrDefault("trial"), map.GetValueOrDefault("magic"), map.ContainsKey("altar"), (int)Number("jungle", 0), (int)Number("canyon", 0), map.GetValueOrDefault("at"), (int)Number("village", 0), map.ContainsKey("talk"), map.ContainsKey("rain"), (int)Number("mist", 0), map.GetValueOrDefault("model"), (int)Number("lake", 0), map.GetValueOrDefault("farewell"), (int)Number("island", 0), map.GetValueOrDefault("people"), (int)Number("kit", 0), map.ContainsKey("vivants"), (int)Number("main", 0), (int)Number("ami", 0), map.ContainsKey("photo"), map.ContainsKey("commandes"), map.ContainsKey("invitation"), map.ContainsKey("banc"), map.ContainsKey("baleine"), map.ContainsKey("avants"), map.ContainsKey("echos"), map.ContainsKey("mondes"), map.ContainsKey("nouveau"), map.ContainsKey("creatif"), map.ContainsKey("apparence"), Number("course", 0), (int)Number("plein", -1)) { Ship = (int)Number("navire", 0), Shrine = map.ContainsKey("sanctuaire") ? Number("sanctuaire", 0) : null, ShrinePitch = map.ContainsKey("pitch") ? (float)Number("pitch", 0) : null, ShrineView = map.GetValueOrDefault("vue"), God = Lumera.Core.Gods.Named(map.GetValueOrDefault("dieu") ?? "")?.God ?? Lumera.Core.God.Dorrun, Plant = Number("plante", 0), Grove = (int)Number("plantes", 0), Weapons = map.ContainsKey("armes"), Offering = map.ContainsKey("autel"), Offerings = map.ContainsKey("offrandes"), Kind = map.TryGetValue("genre", out var kind) ? Enum.Parse<Lumera.Core.ShipKind>(kind) : null, Shadows = (int)Number("ombres", -1), Chat = (int)Number("chat", 0), Waypoints = (int)Number("reperes", 0), Deaths = map.GetValueOrDefault("mort"), Shooters = map.GetValueOrDefault("attaque"), Age = Number("age", 1.2), Essentials = (int)Number("essentiels", 0), Arm = map.ContainsKey("arme") ? (int)Number("arme", 0) : null, Pose = (int)Number("pose", 0), FriendArm = map.ContainsKey("amiarme") ? (int)Number("amiarme", 0) : null, Fire = map.ContainsKey("tir"), Arsenal = map.ContainsKey("arsenal"), Trials = map.GetValueOrDefault("essais"), Wardrobe = map.ContainsKey("parure") ? (int)Number("parure", 0) : null, Angle = (float)Number("angle", 0), Gait = map.GetValueOrDefault("allure", "repos"), Figure = (int)Number("peau", 0), Abysses = map.GetValueOrDefault("abysses"), Wearables = map.GetValueOrDefault("inventory") == "2", Progress = (int)Number("succes", 0), Cinematic = map.GetValueOrDefault("cinematique"), Film = map.GetValueOrDefault("film"), Flight = map.GetValueOrDefault("vol"), FilmFrames = (int)Number("images", 120), Bond = (int)Number("lien", 1), BondFlash = map.ContainsKey("eclair"), Profiled = map.GetValueOrDefault("profil"), Away = Number("loin", 5), Plate = (int)Number("planche", -1), Golem = map.ContainsKey("golem") ? Number("golem", 0) : null, High = Number("haut", 30), Sky = map.ContainsKey("ciel"), Stall = (int)Number("etal", 0), Cart = (int)Number("chariot", 0), Dwarves = map.GetValueOrDefault("nains"), Legend = map.ContainsKey("legende") ? (int)Number("legende", 0) : null, Waking = (float)Number("eveil", 0) };
    }

    private readonly Game _game;
    private readonly Options _options;
    private readonly List<double> _frames = [];
    private int _filmed;
    private double _elapsed, _ready = -1;
    private bool _played, _talked, _struck, _fired, _rewarded;

    public AutoCapture(Game game, Options options) => (_game, _options) = (game, options);

    public override void _Ready()
    {
        if (_options.Trials is { } trials)
        {
            SetProcess(false);
            _game.RunTrials(_options.Capture, trials);
            return;
        }
        var visit = _options.Capture.Length == 0;
        if (!visit) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        // --plein=N : en vrai plein écran sur l'écran N, comme un joueur.
        if (_options.FullScreen >= 0)
        {
            var window = GetWindow();
            window.CurrentScreen = _options.FullScreen;
            window.Mode = Window.ModeEnum.Fullscreen;
        }
        // Un invité garde la position d'arrivée et recule un peu pour voir l'hôte.
        _game.Look(_options.Yaw, _options.Pitch, _options.Height);
        _game.Paused = !_options.Dig && !_options.Alive;
        _game.StepBack(_options.Back);
        if (_options.Shadows >= 0) _game.Shadows = (Lumera.Core.ShadowRange)_options.Shadows;
        if (_options.Altar) _game.GoToAltar();
        if (_options.Island > 0) _game.GoToIsland(_options.Island);
        if (_options.Jungle > 0) _game.GoToJungle(_options.Jungle);
        if (_options.Canyon > 0) _game.GoToCanyon(_options.Canyon);
        if (_options.At is { } place) _game.GoTo(place);
        // --golem=angle --loin=distance --haut=hauteur de l'œil
        if (_options.Golem is { } around) _game.StageGolem(around, _options.Away, _options.High, _options.Sky);
        if (_options.Legend is { } elder) _game.StageLegend(elder, _options.Angle, _options.Away, _options.High, _options.Waking);
        if (_options.Village > 0) _game.GoToVillage(_options.Village,
                    System.Enum.TryParse<Lumera.Core.People>(_options.People, out var people) ? people
                    : _options.Lake > 0 ? Lumera.Core.People.Neli : Lumera.Core.People.Kitsa);
        if (_options.Ship > 0) _game.GoToShip(_options.Ship, _options.Kind);
        _game.ForcedRain = _options.Rain ? 1 : 0;
        if (_options.Mist > 0) _game.GoToMist(_options.Mist);
        if (_options.Lake > 0 && _options.Village == 0) _game.GoToLake(_options.Lake);
        if (_options.Weapons) _game.GiveWeapons();
        if (_options.Offerings) _game.GiveOfferings(_options.God);
        if (_options.Shrine is { } shrine) _game.GoToShrine(shrine, _options.ShrinePitch, _options.God);
        if (_options.ShrineView is { } view) _game.LookAtShrine(view, _options.God);
        // --abysses=galion, station, dedans, phare, galerie, refuge, varech, corail…
        if (_options.Abysses is { } deep) _game.GoToAbyss(deep);
        if (!visit) return;
        _game.Time = _options.Time;
        _game.Paused = false;
        Pointer.Mode = Input.MouseModeEnum.Captured;
        // La plante d'essai et l'autel d'essai attendent que le monde soit affiché.
        SetProcess(_options.Plant > 0 || _options.Offering || _options.Ride is not null);
    }

    public override void _Process(double delta)
    {
        _elapsed += delta;
        if (_options.Capture.Length == 0)
        {
            if (_elapsed <= 1 || !_game.WorldReady) return;
            if (_options.Plant > 0)
            {
                _game.TestPlant(_options.Plant, _options.Grove);
                GD.Print("Plante d'essai posée.");
            }
            if (_options.Offering) _game.TestShrine(_options.God);
            if (_options.Ride is { } mount)
            {
                _game.TestCompanion(Enum.Parse<Lumera.Core.Species>(mount), true);
                GD.Print($"VISITE en selle : {_game.MountedOn}");
            }
            SetProcess(false);
            return;
        }
        if (_options.Join is null) _game.Time = _options.Time;
        if (_ready < 0)
        {
            if (_elapsed > 1 && _game.WorldReady)
            {
                _ready = _elapsed;
                if (_options.Ship > 0) _game.GoToShip(_options.Ship, _options.Kind);
                if (_options.Build) _game.BuildTestPillar();
                if (_options.Essentials > 0) _game.TestEssentials(_options.Essentials);
                if (_options.Plant > 0) _game.TestPlant(_options.Plant, _options.Grove);
                if (_options.Garden) _game.BuildTestGarden();
                if (_options.Plate >= 0)
                    _game.ShowPlate(_options.Plate, Enum.Parse<Lumera.Core.Anim>(_options.Zoo ?? "Repos"));
                else if (_options.Model is { } model)
                    _game.ShowModel(Enum.Parse<Lumera.Core.Species>(model), Enum.Parse<Lumera.Core.Anim>(_options.Zoo ?? "Repos"), _options.Angle, _options.Away > 5 ? _options.Away : 0, Portrait);
                else if (_options.Zoo is { } anim) _game.ShowZoo(Enum.Parse<Lumera.Core.Anim>(anim));
                _game.TestBond = _options.Bond;
                if (_options.Ride is { } ride) _game.TestCompanion(Enum.Parse<Lumera.Core.Species>(ride), true);
                if (_options.Profiled is { } side) _game.TestProfile(Enum.Parse<Lumera.Core.Species>(side), _options.Away);
                if (_options.Whistle is { } call) _game.TestCompanion(Enum.Parse<Lumera.Core.Species>(call), false);
                if (_options.Farewell is { } gone)
                {
                    _game.Paused = false;
                    _game.TestFarewell(Enum.Parse<Lumera.Core.Species>(gone));
                }
                if (_options.Trial is { } wild) _game.TestTrial(Enum.Parse<Lumera.Core.Species>(wild));
                if (_options.Magic is { } gift) _game.TestMagic(Enum.Parse<Lumera.Core.Gift>(gift));
                if (_options.Farm) _game.TestFarm();
                if (_options.Kit > 0) _game.ShowKit(_options.Kit - 1);
                if (_options.Moving) _game.TestMoving();
                if (_options.Held > 0) _game.TestHold(_options.Held);
                if (_options.Photo) _game.PhotoMode();
                if (_options.Flight is { } plan) _game.StageFlight(plan);
                if (_options.Sea) _game.StageSea();
                if (_options.Whale) _game.StageWhale();
                if (_options.Facings) _game.TestFacings();
                if (_options.Echos) _game.TestEchos();
                if (_options.Friend > 0) _game.TestFriend(_options.Friend);
                if (_options.Arsenal) _game.GiveArsenal();
                if (_options.Arm is { } arm) _game.TestArm(arm, _options.Pose);
                if (_options.FriendArm is { } held) _game.TestArmFriend(held, _options.Pose);
                if (_options.Map) _game.ToggleMap();
                if (_options.Waypoints > 0) _game.TestWaypoints(_options.Waypoints);
                if (_options.Wardrobe is { } outfit) _game.TestWardrobe(outfit, _options.Angle, _options.Gait, _options.Figure);
                if (_options.Chest) _game.OpenTestChest();
                if (_options.Inventory) _game.ShowTestInventory(_options.Wearables);
                if (_options.Offering) _game.TestShrine(_options.God);
                if (_options.Chat > 0) _game.TestChat(_options.Chat > 1);
                if (_options.Deaths is { } row) _game.StageDeaths(row);
                if (_options.Shooters is { } shooters)
                {
                    _game.StageDeaths(shooters);
                    _game.TestShooters();
                }
                if (_options.Cinematic is { } scene) _game.TestCinematic(scene);
                if (_options.Cart > 0) _game.TestCart(_options.Cart);
                if (_options.Dwarves is { } pose) _game.ShowDwarves(Enum.Parse<Lumera.Core.Anim>(pose));
                if (_options.Stall > 0) _game.TestBarter(_options.Stall);
            }
            else if (_elapsed > (_options.Film is null ? 90 : 900)) Fail("le monde n'est pas affiché après 90 s");
            return;
        }
        if (_elapsed - _ready < 1) return;
        if (_options.Effect && !_played && _elapsed - _ready > _options.Wait - 1.2)
        {
            _game.ShowMergeEffect();
            _played = true;
        }
        if (_options.Deaths is { } doomed && !_struck && _elapsed - _ready > _options.Wait - _options.Age)
        {
            _game.TestDeaths(doomed);
            _struck = true;
        }
        if (_options.BondFlash && _elapsed - _ready > _options.Wait - 0.3)
        {
            _game.TestBondFlash();
        }
        // La fenêtre d'essai n'a pas la main : sans ceci, le jeu resterait en pause.
        if (_options.Deaths is not null || _options.Shooters is not null || _options.Cart > 0) _game.Paused = false;
        if (_options.Fire && !_fired && _elapsed - _ready > _options.Wait - 0.25)
        {
            _game.Paused = false;
            _game.TestShoot();
            _fired = true;
        }
        if (_options.Dig) _game.TestMine(delta);
        // Juste avant la photo : les annonces s'effacent au bout de quelques secondes.
        if (_options.Progress > 0 && !_rewarded && _elapsed - _ready > _options.Wait - 1.5)
        {
            _game.TestProgress();
            _rewarded = true;
        }
        if (_options.Talk && !_talked && _elapsed - _ready > _options.Wait - 1)
        {
            _game.TestTalk();
            _talked = true;
        }
        // Banc d'essai du chargement : on avance vite, en ligne droite, pendant la mesure.
        if (_options.Run > 0) _game.TestRun(_options.Run * delta);
        _frames.Add(delta);
        if (_elapsed - _ready < _options.Wait) return;

        // --film=dossier : une image par pas, pendant que la caméra avance doucement (lancer avec --fixed-fps 30).
        if (_options.Film is { } folder && _filmed < _options.FilmFrames)
        {
            // Fenêtre cachée (autre bureau) : sans ceci, on filmerait toujours la même image.
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SaveJpg($"{folder}/{_filmed++:D4}.jpg", 0.97f);
            _game.Travel(delta * 2.2, delta * 0.025);
            return;
        }

        // Fenêtre cachée : sans ceci, on enregistrerait une image ancienne.
        RenderingServer.ForceDraw();
        var error = GetViewport().GetTexture().GetImage().SavePng(_options.Capture);
        if (error != Error.Ok) Fail($"capture impossible : {error}");
        var sorted = _frames.OrderByDescending(f => f).ToList();
        var worst = sorted.Take(Math.Max(1, sorted.Count / 100)).Average();
        if (_options.Run > 0)
            GD.Print($"RESULTAT course images_lentes={_frames.Count(f => f > 0.0167)}/{_frames.Count} pire={_frames.Max() * 1000:F0}ms");
        GD.Print($"RESULTAT chargement={_ready:F1}s sections={_game.SectionCount} " +
                 $"fps_moyen={_frames.Count / _frames.Sum():F0} fps_1pourcent={1 / worst:F0} " +
                 $"image={GetWindow().Size} netteté={GetViewport().Scaling3DScale:F2} appels_dessin={Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} rayon={_game.Radius} fusionnés={_game.Merged} animaux={_game.AnimalCount}");
        _game.Save();
        SetProcess(false);
        GetTree().Quit();
    }

    private void Fail(string message)
    {
        GD.PushError(message);
        SetProcess(false);
        GetTree().Quit(1);
    }
}
