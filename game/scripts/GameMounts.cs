using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Le compagnon : épreuve du lien, monte, sifflet et affichage.</summary>
public sealed partial class Game
{
    private const float SaddleHeight = 0.9f;
    /// <summary>De la selle aux pieds du cavalier assis : ses hanches reposent sur le dos.</summary>
    private const float SeatDepth = (float)Saddles.HipHeight;

    /// <summary>La hauteur de la selle selon la monture : la fée-dragon est très grande.</summary>
    private static float Saddle(Species? mount) => (float)Saddles.Height(mount);

    private readonly CompanionWalker _walker = new(new Random());
    private CompanionData? _companion;
    private CreatureView? _mountView, _walkerView;
    private Trial? _trial;
    private Species _trialSpecies;
    private int _trialCreature;
    private Vector3 _trialStart;
    private bool _behind = true;
    /// <summary>Notre personnage, montré en selle quand on se voit de dos.</summary>
    private CreatureView? _riderView;
    private (int Look, int Worn) _riderDress;
    private int _look;
    private bool _wasRiding;
    private double _rideY;

    /// <summary>La monture du joueur, pour les essais.</summary>
    public Species? MountedOn => _body.Mount;
    private bool Riding => _body.Mount is not null || _ride is not null;
    /// <summary>En selle, la vue passe derrière (V pour revenir aux yeux).</summary>
    private bool SeenFromBehind => Riding && _behind;
    private Farewell? _farewell;
    private CreatureView? _farewellView;

    private static string CompanionFile => Pointer.UserFile("companion.json");

    private void DrawTrial() => _hud.ShowTrial(_trial);

    /// <summary>Offrir sa nourriture à une monture sauvage commence l'épreuve.</summary>
    private void Offer(Creature wild)
    {
        var model = Creatures.Get(wild.Species);
        var food = CompanionData.FavoriteFood(wild.Species);
        if (Held != food)
        {
            _hud.Announce($"{model.Name} : offre-lui « {Items.Get(food).Name} ».");
            return;
        }
        if (_companion is not null)
        {
            _hud.Announce($"Tu as déjà un compagnon, {_companion.Name}. Libère-le d'abord (menu).");
            return;
        }
        TakeOne();
        _trialStart = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        (_trialSpecies, _trial) = (wild.Species, new Trial(new Random()));
        _trialCreature = wild.Id;
        _body.Mount = wild.Species;
        (_body.X, _body.Y, _body.Z) = (wild.X, wild.Y + 0.1, wild.Z);
        _hud.Announce("Tiens bon ! Penche-toi avec Q et D pour garder l'équilibre.");
    }

    /// <summary>Pendant l'épreuve, la bête décide où elle va ; on ne fait que se tenir.</summary>
    private void RideTrial(float side, double delta)
    {
        if (_trial is not { } trial) return;
        trial.Update(delta, side);
        var turn = (float)(trial.Elapsed * 1.3);
        _yaw += (float)(trial.Balance * delta * 0.8);
        var flying = Saddles.Flies(_trialSpecies);
        _body.Step(_world.Peek, new MoveInput(MathF.Cos(turn) * 0.5f, MathF.Sin(turn) * 0.5f,
            flying ? trial.Elapsed < 2.5 : !Saddles.Swims(_trialSpecies) && (int)(trial.Elapsed * 2) % 3 == 0, false, false), delta);
        if (trial.Lost) FailTrial();
        else if (trial.Won) Bond();
    }

    private void FailTrial()
    {
        _trial = null;
        _body.Mount = null;
        (_body.X, _body.Y, _body.Z, _body.VelocityY) = (_trialStart.X, _trialStart.Y, _trialStart.Z, 0);
        _hud.Announce("Tu es tombé, sans mal. Offre-lui de nouveau sa nourriture pour réessayer.");
    }

    private void Bond()
    {
        _trial = null;
        var name = _trialSpecies switch
        {
            Species.FeeDragon => "Sylphe", Species.Orque => "Marée", Species.Basilic => "Roc", Species.Drake => "Braise",
            Species.LionAile => "Zéphyr", Species.RaieNuages => "Nuée", Species.AigleTonnerre => "Orage", Species.CerfCerisier => "Pétale",
            Species.OursRuche => "Miel", Species.LoupGivre => "Givre", Species.BelierRoc => "Silex", Species.PanthereLiane => "Ombre",
            Species.TortueMarine => "Nacre", Species.RaieManteau => "Voile", Species.DauphinComete => "Comète",
            Species.TortueMontagne => "Colline", _ => "Rempart",
        };
        _companion = new CompanionData(_trialSpecies, name, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
            { Variant = Creatures.LookOf(_trialSpecies, _trialCreature) };
        _companion.Save(CompanionFile);
        // La bête sauvage devient la nôtre : elle ne reste pas en double.
        if (Session is ClientSession client) client.Interact(_trialCreature, Wildlife.TameGesture);
        else _wildlife.Tame(_trialCreature);
        _merge.Play(new Vector3((float)_body.X, (float)_body.Y + 1, (float)_body.Z));
        _sinceBond = 0;
        CelebrateBond(name, () => _hud.Announce($"Le lien est créé ! {name} est ton compagnon. X : descendre · G : siffler · V : vue."));
    }

    /// <summary>Monté sur le basilic : le rôdeur le plus proche devient pierre.</summary>
    private bool Petrify()
    {
        if (_body.Mount != Species.Basilic || _trial is not null) return false;
        var shadow = (Session is ClientSession guest ? guest.Wild : _wildlife.All)
            .Where(c => Wildlife.IsShadow(c.Species))
            .Select(c => (c, d: Math.Pow(c.X - _body.X, 2) + Math.Pow(c.Y - _body.Y, 2) + Math.Pow(c.Z - _body.Z, 2)))
            .Where(p => p.d < 49).OrderBy(p => p.d).Select(p => p.c).FirstOrDefault();
        if (shadow is null) return false;
        _actionCooldown = 2.5;
        _merge.Play(new Vector3((float)shadow.X, (float)shadow.Y + 0.6f, (float)shadow.Z));
        _sounds.Play(Sound.Basilic);
        if (Session is ClientSession client) client.Interact(shadow.Id, Wildlife.PetrifyGesture);
        else
        {
            var result = _wildlife.Interact(shadow.Id, Wildlife.PetrifyGesture, Myself);
            if (result.Count > 0) Receive(result.Item, result.Count);
            if (result.Message is { } text) _hud.Announce(text);
        }
        return true;
    }

    private void Mount()
    {
        if (_companion is not { } c) return;
        _body.Mount = c.Species;
        (_body.X, _body.Y, _body.Z) = (_walker.Body.X, _walker.Body.Y + 0.1, _walker.Body.Z);
        _body.MoveToSafety(_world.Peek, false);
        _walker.Hide();
    }

    /// <summary>Dans une chute : la compagne fée-dragon nous reprend sur son dos ; une sauvage proche amortit.</summary>
    private void CatchFall(Func<BlockPos, Block?> blockAt)
    {
        if (_trial is not null || !_body.NeedsCatch(blockAt)) return;
        if (_companion is { } c && Saddles.Flies(c.Species))
        {
            _body.Mount = c.Species;
            _body.VelocityY = 0;
            _walker.Hide();
            _sounds.Play(Sound.Sifflet);
            _hud.Announce($"{c.Name} te rattrape en plein vol !");
            return;
        }
        var near = (Session is ClientSession guest ? guest.Wild : _wildlife.All).Any(a => a.Species == Species.FeeDragon &&
            Math.Abs(a.X - _body.X) < 40 && Math.Abs(a.Z - _body.Z) < 40 && Math.Abs(a.Y - _body.Y) < 60);
        if (!near) return;
        _body.Cradle();
        _sounds.Play(Sound.Sifflet);
        _hud.Announce("Une fée-dragon sauvage amortit ta chute.");
    }

    private Ride? _ride;

    private IEnumerable<Creature> Wild => Session is ClientSession guest ? guest.Wild : _wildlife.All;

    private void Travel(double delta)
    {
        var mount = Wild.FirstOrDefault(c => c.Id == _ride!.CreatureId);
        _body.Flying = false;
        if (!_ride!.Update(_body, mount, delta)) Alight();
        else Live(delta);
    }

    /// <summary>Fin du trajet : on glisse doucement jusqu'au sol.</summary>
    private void Alight()
    {
        var rode = _ride?.Species;
        _ride = null;
        _body.Cradle();
        _hud.Announce(rode == Species.Baleine ? "Te voilà sur son dos." : "Tu redescends doucement.");
    }

    /// <summary>Avant d'être ramené chez soi : on quitte la balade et on lâche la liane.</summary>
    private void LeaveEverything()
    {
        LeaveCart();
        _ride = null;
        _body.Unhook();
    }

    private void Dismount()
    {
        if (_body.Mount is not { } species || _trial is not null) return;
        _walker.Leave(species, _body.X, _body.Y, _body.Z, _yaw);
        _body.Mount = null;
        // La tortue-montagne est trop grande pour qu'on descende sur place : on se retrouve à côté d'elle.
        if (Colossi.Tramples(species)) _body.StepOff(_world.Peek, _yaw, Wildlife.Girth(species) + 1.5);
        else _body.MoveToSafety(_world.Peek, false);
    }

    public void Whistle()
    {
        if (_companion is not { } c)
        {
            _hud.Announce("Tu n'as pas encore de compagnon.");
            return;
        }
        _sounds.Play(Sound.Sifflet);
        if (_body.Mount is null) _walker.Whistle(c.Species, _body.X, _body.Y, _body.Z);
    }

    private double _ridden;

    /// <summary>Le temps passé sur son dos renforce le lien ; on le note toutes les vingt secondes.</summary>
    private void GrowBond(double delta)
    {
        _body.Bond = _companion?.Strength ?? 1;
        // Le compagnon d'essai (BondedMs = 1) n'est pas enregistré.
        if (_companion is not { BondedMs: > 1 } c || _body.Mount != c.Species || _trial is not null) return;
        _ridden += delta;
        if (_ridden < 20 || CompanionData.Load(CompanionFile) is not { } saved) return;
        var grown = saved with { Seconds = saved.Seconds + _ridden };
        _ridden = 0;
        grown.Save(CompanionFile);
        _companion = grown;
        if (grown.Strength > saved.Strength) _hud.Announce($"Ton lien avec {grown.Name} grandit : il est {grown.StrengthName}.");
    }

    private double _carriedAt;

    private void UpdateCompanion(double delta)
    {
        // Libéré ou renommé depuis le menu.
        if (_companion is null || _walker.Body.Species != _companion.Species)
            _walker.Hide();
        if (!Paused) GrowBond(delta);
        // Posé sur un pont, il voyage avec le navire et attend là (le monde sous lui n'est que de l'eau).
        if (_walker.Present && !_walker.Coming && _world.CarryAboard(_walker.Body, _carriedAt)) _walker.Body.Anim = Anim.Repos;
        else if (!Paused && _walker.Update(_world, _body.X, _body.Y, _body.Z, delta) is { } message) _hud.Announce(message);
        _carriedAt = _world.SailTime;

        var riding = _body.Mount;
        var rise = delta > 0 ? (_body.Y - _rideY) / delta : 0;
        _rideY = _body.Y;
        var airborne = (Saddles.Flies(riding) && !_body.MountWalking) || Saddles.Swims(riding);
        if (_mountView is not null)
        {
            _mountView.Dive = airborne ? Pitching(rise) : 0;
            _mountView.DivePivot = Saddle(riding) - 0.4f;
        }
        Show(ref _mountView, riding, new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z), _yaw,
            _body.MountWalking ? MovingKeys ? Anim.Marche : Anim.Repos
            : Saddles.Flies(riding) || _body.Gliding ? Anim.Vol
            : _body.Climbing ? Anim.Marche
            : MovingKeys || _flight is not null ? Anim.Fuite : Anim.Repos,
            // La tortue montée marche plus vite qu'à l'état sauvage : ses pattes suivent.
            Colossi.Tramples(riding) && MovingKeys ? delta * 5 : delta, RideLook);
        ShowRider(delta);
        ShowBond(delta, riding);
        UpdateFarewell(delta);
        var walking = _walker.Body;
        Show(ref _walkerView, _walker.Present ? walking.Species : null,
            new Vector3((float)walking.X, (float)walking.Y, (float)walking.Z), walking.Yaw, walking.Anim, delta, _companion?.Look ?? 0);
        _walkerView?.SetBond(_companion?.Strength ?? 0, walking.Species);

        if (Session is not null)
        {
            // Pendant l'adieu, les amis voient aussi la créature s'en aller.
            var shown = _farewell?.Body ?? (_walker.Present ? walking : null);
            var at = shown ?? walking;
            Session.Mounting = new(riding, shown?.Species, (float)at.X, (float)at.Y, (float)at.Z, at.Yaw, at.Anim,
                (byte)(_farewell is not null ? _farewellLook : riding is not null ? RideLook : _companion?.Look ?? 0),
                // Pas de motifs sur une bête sauvage (épreuve) ni sur une autre que le compagnon.
                (byte)(_trial is null && _companion is { } bound && (riding is null || riding == bound.Species) ? bound.Strength : 0));
        }
    }

    /// <summary>Depuis combien de temps le lien a été créé : au début, les motifs jettent un éclair.</summary>
    private double _sinceBond = 1000;

    /// <summary>Les mêmes motifs sur le bras, sur le cavalier et sur la bête liée (pas sur la sauvage de l'épreuve).</summary>
    private void ShowBond(double delta, Species? riding)
    {
        if (!Paused) _sinceBond += delta;
        var level = _trial is null ? _companion?.Strength ?? 0 : 0;
        var mount = _companion?.Species ?? default;
        _mountView?.SetBond(riding == mount ? level : 0, mount);
        _riderView?.SetBond(level, mount);
        _hands.SetBond(level, mount);
    }

    private void ShowRider(double delta)
    {
        // Chaque fois qu'on monte, on se voit sur sa bête.
        if (Riding && !_wasRiding) _behind = true;
        _wasRiding = Riding;
        var dress = (_look, _worn.Code);
        if (_riderView is not null && (!SeenFromBehind || dress != _riderDress))
        {
            _riderView.QueueFree();
            _riderView = null;
        }
        if (!SeenFromBehind) return;
        if (_riderView is null)
        {
            _riderDress = dress;
            _riderView = new CreatureView(Species.Veilleur, variant: _look, worn: dress.Code);
            AddChild(_riderView);
        }
        // Assis sur le dos, et il suit la bête quand elle pique ou se cabre. En balade, le corps y est déjà.
        var pivot = _body.Mount is null ? 0 : Saddle(_body.Mount) - 0.4f;
        var lift = (_body.Mount is null ? 0 : Saddle(_body.Mount)) - SeatDepth + (_mountView?.Bob ?? 0);
        var dive = _mountView?.Diving ?? 0;
        var ahead = (float)Saddles.Ahead(_body.Mount);
        var seat = new Basis(Vector3.Up, _yaw) * (new Basis(Vector3.Right, dive) * new Vector3(0, lift - pivot, -ahead));
        _riderView.Position = new Vector3((float)_body.X, (float)_body.Y + pivot, (float)_body.Z) + seat;
        _riderView.Rotation = new Vector3(0, _yaw, 0);
        _riderView.Seated = true;
        _riderView.Dive = dive * 0.7f;
        _riderView.Animate(Anim.Repos, delta);
    }

    /// <summary>La robe de la monture : la bête de l'épreuve, sinon le compagnon.</summary>
    private int RideLook => _trial is not null ? Creatures.LookOf(_trialSpecies, _trialCreature) : _companion?.Look ?? 0;

    /// <summary>L'inclinaison d'après la montée ou la descente : un franc piqué en descendant, moins en montant.</summary>
    private static float Pitching(double rise) => Math.Clamp(MathF.Atan2((float)rise, 8) * 1.3f, -1f, 0.45f);

    /// <summary>Le sol est-il sous cette créature ?</summary>
    private bool OnSolid(Vector3 p) =>
        _world.Peek(new BlockPos(Mathf.FloorToInt(p.X), Mathf.FloorToInt(p.Y - 0.35f), Mathf.FloorToInt(p.Z))) is { } b && Blocks.IsSolid(b);

    private bool MovingKeys => Pressed(Act.Forward) || Pressed(Act.Left) || Pressed(Act.Back) || Pressed(Act.Right);

    /// <summary>Crée, déplace ou retire l'affichage d'une créature.</summary>
    private void Show(ref CreatureView? view, Species? species, Vector3 at, float yaw, Anim anim, double delta, int look)
    {
        if (view is not null && (view.Species != species || view.Variant != Creatures.LookOf(view.Species, look)))
        {
            view.QueueFree();
            view = null;
        }
        if (species is not { } kind) return;
        if (view is null)
        {
            view = new CreatureView(kind, variant: look);
            AddChild(view);
        }
        view.Position = at;
        view.Rotation = new Vector3(0, yaw, 0);
        view.Animate(anim, delta);
    }

    /// <summary>La monture et le compagnon d'un autre joueur.</summary>
    private void ShowOthersMounts(int id, Lumera.Core.Net.Veilleur other, Vector3 at, double delta, bool moving)
    {
        _others.TryGetValue(id, out var views);
        var m = other.Mounting;
        var landed = Saddles.Flies(m.Ride) && OnSolid(at);
        if (views.Ride is { } ridden && delta > 0)
        {
            ridden.Dive = Saddles.Flies(m.Ride) && !landed ? Pitching((at.Y - ridden.Position.Y) / delta) : 0;
            ridden.DivePivot = Saddle(m.Ride) - 0.4f;
        }
        Show(ref views.Ride, m.Ride, at, other.Yaw,
            landed ? moving ? Anim.Marche : Anim.Repos : Saddles.Flies(m.Ride) ? Anim.Vol : Anim.Marche, delta, m.Look);
        Show(ref views.Companion, m.Companion, new Vector3(m.X, m.Y, m.Z), m.Yaw, m.Anim, delta, m.Look);
        // Ses motifs du lien, sur lui, sa monture et son compagnon.
        if ((m.Ride ?? m.Companion) is { } bonded)
        {
            views.Ride?.SetBond(m.Bond, bonded);
            views.Companion?.SetBond(m.Bond, bonded);
            _avatars.GetValueOrDefault(id)?.SetBond(m.Bond, bonded);
        }
        else _avatars.GetValueOrDefault(id)?.SetBond(0, default);
        _others[id] = views;
    }

    private readonly Dictionary<int, (CreatureView? Ride, CreatureView? Companion)> _others = [];

    private void ForgetOther(int id)
    {
        if (!_others.Remove(id, out var views)) return;
        views.Ride?.QueueFree();
        views.Companion?.QueueFree();
    }

    private void PlaceCamera()
    {
        var eye = new Vector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        _camera.Rotation = new Vector3(_pitch, _yaw, 0);
        if (!Riding)
        {
            _camera.Position = eye;
            return;
        }
        if (_flight is not null)
        {
            FlightCamera();
            return;
        }
        if (_body.Mount is not null) eye = Seat(eye);
        var colossus = Colossi.Tramples(_body.Mount);
        if (_behind)
        {
            // Recule tant qu'aucun bloc ne gêne.
            // Derrière la tortue-montagne, on prend de la hauteur pour voir par-dessus sa montagne.
            if (colossus) _camera.Rotation = new Vector3(Math.Clamp(_pitch - 0.95f, -1.5f, 1.5f), _yaw, 0);
            var back = new Basis(Quaternion.FromEuler(_camera.Rotation)).Z;
            var free = 0f;
            // Un peu plus haut que la tête, pour voir le cavalier et sa monture.
            // Les montures volantes sont larges : on recule davantage pour les voir en entier.
            var wide = Saddles.Flies(_body.Mount);
            eye.Y += colossus ? 2.5f : wide ? 2.2f : 0.8f;
            while (free < (colossus ? 15 : wide ? 10.5f : 7))
            {
                var at = eye + back * (free + 0.4f);
                // Les arbres que la tortue traverse ne ramènent pas la vue dans sa carapace.
                if (_world.PeekAt(at.X, at.Y, at.Z) is not { } b || Colossi.Stops(_world.Peek, Cell(at), b, colossus)) break;
                free += 0.2f;
            }
            eye += back * free;
        }
        _camera.Position = eye;
    }

    /// <summary>Des yeux à pied à ceux du cavalier assis sur sa selle.</summary>
    /// <summary>
    /// D'où part le regard qui vise un bloc. Sur la tortue-montagne, on vise depuis la selle, là où l'on est assis,
    /// et non depuis le sol sous la carapace.
    /// </summary>
    private System.Numerics.Vector3 AimEye()
    {
        var eye = new Vector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        if (Colossi.Tramples(_body.Mount)) eye = Seat(eye) - new Vector3(0, SeatDepth, 0);
        return new(eye.X, eye.Y, eye.Z);
    }

    private Vector3 Seat(Vector3 eye) =>
        eye + new Vector3(0, Saddle(_body.Mount), 0) + new Basis(Vector3.Up, _yaw) * new Vector3(0, 0, -(float)Saddles.Ahead(_body.Mount));

    private static BlockPos Cell(Vector3 v) => new(Mathf.FloorToInt(v.X), Mathf.FloorToInt(v.Y), Mathf.FloorToInt(v.Z));

    public void ReloadCompanion() => _companion = CompanionData.Load(CompanionFile);

    /// <summary>Le compagnon vient d'être libéré : la petite scène d'adieu.</summary>
    public void ForgetCompanion()
    {
        var released = _companion;
        var riding = _body.Mount is not null;
        _companion = null;
        _body.Mount = null;
        if (released is null) return;

        // Il part de là où il est ; trop loin, il revient d'abord saluer devant nous.
        var here = _walker.Body;
        var near = _walker.Present && Math.Pow(here.X - _body.X, 2) + Math.Pow(here.Z - _body.Z, 2) < 144;
        (double X, double Y, double Z) at = near ? (here.X, here.Y, here.Z)
            : (_body.X - Math.Sin(_yaw) * (riding ? 3 : 5), _body.Y, _body.Z - Math.Cos(_yaw) * (riding ? 3 : 5));
        if (Saddles.Swims(released.Species) && !near)
        {
            if (CompanionWalker.WaterNear(_world, at.X, at.Y, at.Z) is not { } water)
            {
                _hud.Announce($"Adieu, {released.Name}. Loin de l'eau, tu entends son chant s'éloigner.");
                _sounds.Play(Sound.Orque);
                return;
            }
            at = water;
        }
        _walker.Hide();
        _farewell = new Farewell(released.Species, at.X, at.Y, at.Z, _body.X, _body.Z);
        _farewellName = released.Name;
        _farewellLook = released.Look;
        // On se tourne vers lui.
        _yaw = (float)Math.Atan2(_body.X - at.X, _body.Z - at.Z);
        _pitch = -0.15f;
        _sounds.Play(Sounds.Voice(released.Species));
        _hud.Announce($"Adieu, {released.Name}…");
    }

    private string _farewellName = "";
    private int _farewellLook;

    private void UpdateFarewell(double delta)
    {
        if (_farewell is not { } scene) return;
        if (!Paused) scene.Update(_world, delta);
        var body = scene.Body;
        var at = new Vector3((float)body.X, (float)body.Y, (float)body.Z);
        Show(ref _farewellView, scene.Done ? null : body.Species, at, body.Yaw, body.Anim, delta, _farewellLook);
        if (!scene.Done) return;
        _farewell = null;
        _merge.Play(at + Vector3.Up);
        _sounds.Play(Sound.Carillon);
        _hud.Announce($"{_farewellName} est retourné à la nature. Tu gardes son souvenir.");
    }

    /// <summary>Test : offre sa nourriture à une monture sauvage, comme un clic droit.</summary>
    public void TestTrial(Species species)
    {
        _companion = null;
        _bag.Add(CompanionData.FavoriteFood(species), 3);
        Offer(_wildlife.Add(species, _body.X, _body.Y, _body.Z - 3));
    }

    /// <summary>Test : lie un compagnon puis le libère, pour voir l'adieu.</summary>
    public void TestFarewell(Species species)
    {
        _companion = new CompanionData(species, "Essai", 1);
        ForgetCompanion();
    }

    /// <summary>Test : la force du lien d'essai, et l'éclair de sa création.</summary>
    public int TestBond = 1;
    public void TestBondFlash() => _sinceBond = 0.15;

    /// <summary>Test : le compagnon de profil, posé devant nous, pour voir ses motifs et ceux du bras.</summary>
    public void TestProfile(Species species, double away)
    {
        TestCompanion(species, false);
        _walker.Leave(species, _body.X - Math.Sin(_yaw) * away, _body.Y, _body.Z - Math.Cos(_yaw) * away, _yaw + MathF.PI / 2);
    }

    /// <summary>Test : lie un compagnon et le monte, ou le siffle.</summary>
    public void TestCompanion(Species species, bool ride)
    {
        // Cerf ou baleine : un trajet d'essai, sans compagnon.
        if (ride && Wildlife.CanCarry(species))
        {
            var mount = _wildlife.Add(species, _body.X, _body.Y + (species == Species.Baleine ? 40 : 0), _body.Z);
            _wildlife.Interact(mount.Id, 0);
            _ride = new Ride(mount.Id, species);
            Paused = false;
            return;
        }
        _companion = new CompanionData(species, "Essai", 1, Seconds: (Math.Clamp(TestBond, 1, 5) - 1) * CompanionData.SecondsPerLevel);
        if (ride)
        {
            _body.Mount = species;
            return;
        }
        // Posé devant, à une douzaine de blocs, pour qu'on le voie venir.
        _walker.Leave(species, _body.X + 1, _body.Y, _body.Z - 12, 0);
        _walker.Whistle(species, _body.X, _body.Y, _body.Z);
    }
}
