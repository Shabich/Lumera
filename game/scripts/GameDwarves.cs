using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>L'air des Forgefonds : des braises qui montent et une poussière qui flotte, autour du joueur.</summary>
public sealed partial class Game
{
    private CpuParticles3D? _embers, _dust;

    private float _forge;
    private readonly Barter _barter = new();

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
        _hud.OpenBarter(_barter, city is null ? 0 : city.X * 31 + city.Z, goods, $"{title} · {DwarfCity.Name}", () => _world.SailTime);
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
