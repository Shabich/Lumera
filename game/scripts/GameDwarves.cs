using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>L'air des Forgefonds : des braises qui montent et une poussière qui flotte, autour du joueur.</summary>
public sealed partial class Game
{
    private CpuParticles3D? _embers, _dust;

    private float _forge;
    private readonly Barter _barter = new();

    /// <summary>Le Martelin d'une cité cachée : ce qu'il porte, et son lit quand il dort.</summary>
    private DwarfState? LiveDwarf(CreatureView view, Creature c, Vector3 target)
    {
        if (CitizenOfView(c) is not var (society, citizen)) return null;
        var state = society.At(citizen, _world.SailTime);
        view.Hold(state.Carrying, _materials);
        if (state.Bed is { } bed && !state.Walking && c.Anim == Anim.Repos)
        {
            Recline(view, bed);
            // Plus petit et plus large qu'un veilleur : posé sur le matelas, pas dedans.
            view.Position += Vector3.Up * 0.2f;
        }
        else if (view.Lying) (view.Lying, view.Position) = (false, target);
        return state;
    }

    private (DwarfSociety, int)? CitizenOfView(Creature c) =>
        Wildlife.CitizenOf(c.Id) is var citizen and >= 0 && citizen < DwarfSociety.Count &&
        _world.Generator.DwarfCityAt(c.X, c.Y, c.Z) is { Deep: true } city ? (DwarfSociety.Of(city), citizen) : null;

    // ----- Les bulles et la découverte -----

    private const float TalkReach = 10;
    private readonly List<Label3D> _bubbles = [];
    private double _sinceHint;

    /// <summary>Les bulles des quatre plus proches ; la première rencontre révèle la cité ; au loin, des indices.</summary>
    private void UpdateDwarfTalk(IEnumerable<Creature> all)
    {
        var here = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        var used = 0;
        var dwarves = all.Where(c => c.Species == Species.Martelin && Wildlife.CitizenOf(c.Id) >= 0 && _animals.ContainsKey(c.Id))
            .Select(c => (c, far: here.DistanceTo(_animals[c.Id].Position))).Where(d => d.far < 14).OrderBy(d => d.far).ToList();
        foreach (var (c, far) in dwarves)
        {
            if (used >= 4 || CitizenOfView(c) is not var (society, citizen)) continue;
            Discover(society.City, far, (float)Math.Abs(c.Y - _body.Y));
            if (far > TalkReach || far < 1.6f) continue;
            var time = _world.SailTime;
            var state = society.At(citizen, time);
            var angry = c.Anim == Anim.Riposte;
            var line = DwarfTalk.Line(society, citizen, state, time, angry, far < 4 && !state.Walking);
            // Deux marcheurs qui se croisent se saluent.
            if (!angry && state.Walking)
                foreach (var (o, _) in dwarves)
                    if (o.Id > c.Id && Math.Abs(o.X - c.X) + Math.Abs(o.Z - c.Z) < 2.2 && o.Anim == Anim.Marche)
                        line = DwarfTalk.Greeting(society, Wildlife.CitizenOf(o.Id), time);
            if (line is null) continue;
            if (used >= _bubbles.Count)
            {
                var label = new Label3D
                {
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 40, PixelSize = 0.0032f, OutlineSize = 12,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Shaded = false,
                };
                AddChild(label);
                _bubbles.Add(label);
            }
            var bubble = _bubbles[used++];
            bubble.Text = line;
            bubble.Modulate = angry ? new Color("ff8a70") : new Color("fff0d0");
            // Les voisins ne parlent pas à la même hauteur : les bulles ne se couvrent pas.
            bubble.Position = _animals[c.Id].Position + Vector3.Up * (1.65f + citizen % 3 * 0.17f);
            bubble.Visible = true;
        }
        for (var i = used; i < _bubbles.Count; i++) _bubbles[i].Visible = false;
        HintDwarves();
    }

    private void Discover(DwarfCity city, float far, float above)
    {
        if (far > 13 || above > 4 || !_bag.Cities.Add(city.Key)) return;
        _hud.Announce($"Tu as découvert les {DwarfCity.Name}, la cité cachée des Martelins !");
        _sounds.Play(Sound.VoixMartelin);
        _sinceSave = Math.Max(_sinceSave, 29);
    }

    /// <summary>Déjà profond et pas loin : un coup de pioche ou de marteau, étouffé, du bon côté.</summary>
    private void HintDwarves()
    {
        _sinceHint += GetProcessDeltaTime();
        if (_sinceHint < 7 || Paused) return;
        _sinceHint = 0;
        if (_world.Generator.DwarfCityAt(_body.X, HiddenPlan.Floor, _body.Z) is not { Deep: true } city ||
            _body.Y > city.Floor + 80 || city.Inside(_body.X, _body.Y, _body.Z) && _animals.Count > 0 && _body.Y < city.Floor + 20) return;
        var toward = new Vector3((float)(city.X - _body.X), (float)(city.Floor + 4 - _body.Y), (float)(city.Z - _body.Z));
        if (toward.LengthSquared() < 1) return;
        var at = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z) + toward.Normalized() * 18;
        _sounds.PlayAt(GD.Randf() < 0.6f ? Sound.Pioche : Sound.Enclume, at);
    }

    /// <summary>La pioche ou le marteau qui porte : le bruit et les éclats, au rythme du geste.</summary>
    private void DwarfWork(CreatureView view, Creature c, double before)
    {
        if (c.Anim != Anim.Travail || !Martelins.Struck(before, view.Time)) return;
        var distance = view.Position.DistanceSquaredTo(_camera.GlobalPosition);
        if (distance > 26 * 26) return;
        var forward = new Vector3(-MathF.Sin(view.Rotation.Y), 0, -MathF.Cos(view.Rotation.Y));
        var smith = Martelins.JobOf(Creatures.LookOf(Species.Martelin, c.Id)) == DwarfJob.Forgeron;
        var at = view.Position + forward * (smith ? 0.8f : 0.95f) + Vector3.Up * (smith ? 0.85f : 0.75f);
        _sounds.PlayAt(smith ? Sound.Enclume : Sound.Pioche, at);
        if (distance > 20 * 20) return;
        // Le forgeron fait voler des étincelles ; le mineur, des éclats de roche et de minerai.
        Fx.Spray(at, -forward + Vector3.Up, new Color(smith ? "ffb040" : "8a8280"), smith ? 3.5f : 2.6f, smith ? 0.6f : 1);
        Fx.Spray(at, -forward + Vector3.Up * 1.5f, new Color("ffe080"), 3, 0.5f);
    }

    /// <summary>Clic droit sur un Martelin : le marchand ouvre son étal, les autres ont un mot à dire.</summary>
    private void TalkDwarf(Creature dwarf)
    {
        var look = Creatures.LookOf(Species.Martelin, dwarf.Id);
        _sounds.PlayAt(Sound.VoixMartelin, new Vector3((float)dwarf.X, (float)dwarf.Y + 1, (float)dwarf.Z));
        if (CitizenOfView(dwarf) is var (society, citizen))
        {
            var who = society.Citizens[citizen];
            if (who.Role == DwarfRole.Marchand && society.At(citizen, _world.SailTime) is { Deed: DwarfDeed.Vend })
            {
                OpenBarter(Martelins.GoodsOf(look), $"{who.Name}, {DwarfSociety.Trade(who)}", dwarf.X, dwarf.Z);
                return;
            }
            var state = society.At(citizen, _world.SailTime);
            var said = DwarfTalk.Line(society, citizen, state, _world.SailTime, dwarf.Anim == Anim.Riposte, true) ?? "Bonne mine à toi !";
            _hud.Announce($"{who.Name}, {DwarfSociety.Trade(who)} — « {said} »");
            return;
        }
        if (Martelins.JobOf(look) == DwarfJob.Marchand)
        {
            OpenBarter(Martelins.GoodsOf(look), Martelins.Title(look), dwarf.X, dwarf.Z);
            return;
        }
        string[] words = Martelins.JobOf(look) switch
        {
            DwarfJob.Mineur => ["« Le cuivre chante, si on sait tendre l'oreille. »", "« Gare aux chariots, ils ne freinent pas pour les rêveurs. »", "« Plus bas, il y a de l'or. Plus bas encore, il y a plus bas. »"],
            DwarfJob.Forgeron => ["« Un bon fer, ça se frappe tant qu'il rougit. »", "« Le Premier Forgeron nous regarde. Tape juste. »"],
            _ => ["« Tu as vu la Grande Cloche ? Quatre cadrans, et pas deux d'accord. »", "« Chez l'outilleuse, on murmure qu'il y a une pioche à runes. Pour les amis. »", "« Une chope, et la montagne est moins lourde. »", "« Marchande sans peur, mais sans insulter la barbe. »"],
        };
        _hud.Announce($"{Martelins.Title(look)} — {words[(dwarf.Id + (int)(_world.SailTime / 7)) % words.Length]}");
    }

    private void OpenBarter(DwarfGoods goods, string title, double x, double z)
    {
        var city = _world.Generator.NearestDwarfCity(x, z);
        // Dans la cité cachée, la boutique ne vend que ce que les porteurs ont livré.
        Func<int?>? left = city is not { Deep: true } ? null
            : () => _barter.Left(city.Key, goods, DwarfSociety.Of(city).Stock(goods, _world.SailTime), _world.SailTime);
        _hud.OpenBarter(_barter, city?.Key ?? 0, goods, $"{title} · {DwarfCity.Name}", () => _world.SailTime, left);
        _hud.Bartered = _ =>
        {
            _sounds.Play(Sound.Ramasse);
            // Le sac a changé : vite sur le disque.
            _sinceSave = Math.Max(_sinceSave, 29);
        };
        Pointer.Mode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Essai : ouvre directement un étal (1 minerais, 2 outils, 3 lampes, 4 vivres), de quoi payer dans le sac.</summary>
    public void TestBarter(int goods)
    {
        foreach (var (item, count) in new[] { ((int)Block.Houille, 40), ((int)Block.FilonCuivre, 20), ((int)Block.FilonOr, 6), ((int)Block.Lunargent, 8), ((int)Block.Cristal, 4), (Items.Pain, 9), (Items.Cuir, 6) })
            _bag.Add(item, count);
        _bag.Renown = Math.Max(_bag.Renown, 6);
        var g = (DwarfGoods)Math.Clamp(goods, 1, 4);
        OpenBarter(g, Martelins.Title(Martelins.Merchants + goods - 1), _body.X, _body.Z);
    }

    /// <summary>Essai : l'heure des Martelins (et des chariots).</summary>
    public void SetDwarfClock(double seconds) => _world.SailTime = seconds;

    /// <summary>Essai : les treize apparences en deux rangs, face au joueur, dans la pose demandée.</summary>
    public void ShowDwarves(Anim anim)
    {
        var forward = new Vector3(-MathF.Sin(_yaw), 0, -MathF.Cos(_yaw));
        var right = new Vector3(MathF.Cos(_yaw), 0, -MathF.Sin(_yaw));
        for (var look = 0; look < Martelins.Looks; look++)
        {
            var back = look < 7;
            var view = new CreatureView(Species.Martelin, id: look, variant: look)
            {
                Position = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z)
                    + Vector3.Up * (back ? 0.95f : 0) + forward * (back ? 4.8f : 3.6f) + right * (back ? look - 3 : look - 9.5f) * 1.05f,
                Rotation = new Vector3(0, _yaw + MathF.PI - 0.25f, 0),
            };
            AddChild(view);
            _zoo.Add((view, anim));
        }
    }

    private void UpdateDwarfAir(bool inCity)
    {
        if (!inCity && _embers is null) return;
        _embers ??= Motes(90, 5, new Color("ff8a30"), 0.09f, 0.7f, glows: true);
        _dust ??= Motes(160, 9, new Color(0.95f, 0.82f, 0.62f, 0.35f), 0.05f, 0.04f, glows: false);
        foreach (var motes in (CpuParticles3D[])[_embers, _dust])
        {
            motes.Emitting = inCity && !Paused;
            motes.Visible = inCity;
            motes.GlobalPosition = _camera.GlobalPosition;
        }
    }

    private CpuParticles3D Motes(int amount, double life, Color color, float size, float rise, bool glows)
    {
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = color,
            Transparency = color.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
            EmissionEnabled = glows,
            Emission = color,
            EmissionEnergyMultiplier = 2,
        };
        var motes = new CpuParticles3D
        {
            Mesh = new BoxMesh { Size = new Vector3(size, size, size), Material = material },
            Amount = amount,
            Lifetime = life,
            Preprocess = life,
            LocalCoords = false,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(16, 6, 16),
            Direction = Vector3.Up,
            Spread = 40,
            Gravity = new Vector3(0, rise * 0.25f, 0),
            InitialVelocityMin = rise * 0.3f,
            InitialVelocityMax = rise,
            ScaleAmountMin = 0.4f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(motes);
        return motes;
    }
}
