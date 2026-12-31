using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Affiche un modèle en pavés et joue ses animations (décrites dans Lumera.Core).</summary>
public sealed partial class CreatureView : Node3D
{
    private readonly CreatureModel _model;
    private readonly Node3D _body = new();
    /// <summary>Porte le corps : c'est lui qui recule quand on est frappé.</summary>
    private readonly Node3D _recoil = new();
    private readonly Node3D _leaning = new();
    private double _struck = 1;
    private Vector3 _away;
    private readonly Dictionary<Limb, Node3D> _limbs = [];
    private double _time, _since;
    private Anim _anim;

    public Species Species => _model.Species;
    /// <summary>Le réveil d'une légendaire (0 endormie, 1 dressée).</summary>
    public float Wake;
    /// <summary>Ses motifs ont leur propre peinture : éteints quand elle dort, vifs à l'éveil.</summary>
    private StandardMaterial3D? _motifs;
    private CpuParticles3D? _motes;
    /// <summary>L'instant de son animation : la baleine solide suit ce qu'on voit.</summary>
    public double Time => _time;
    public int Variant => _variant;

    private Node3D? _item;
    private int _holding;
    /// <summary>0 : rien ; 1 : arme bandée ; 2 : pavois levé.</summary>
    public byte Stance;
    private static readonly StandardMaterial3D HeldPaint = Paint();

    /// <summary>Ce qu'un veilleur a dans la main droite ; 0 pour rien.</summary>
    public void Hold(int item, BlockMaterials materials)
    {
        if (item == _holding || !_limbs.TryGetValue(Limb.ArmR, out var arm)) return;
        _holding = item;
        _item?.QueueFree();
        _item = null;
        if (item <= 0 || !Items.IsKnown(item)) return;
        _item = HeldModel.Build(item, materials, HeldPaint, others: true);
        // La paume, par rapport à l'épaule.
        _item.Position = new Vector3(0.055f, -0.54f, -0.03f);
        arm.AddChild(_item);
    }

    /// <summary>L'apparence parmi celles de l'espèce.</summary>
    private readonly int _variant;
    /// <summary>Les parures portées (voir <see cref="Lumera.Core.Worn"/>) ; 0 : aucune.</summary>
    private readonly int _worn;

    private Label3D? _label;
    private bool _lying;
    /// <summary>Allongé dans un lit : le nom reste au-dessus de lui, pas au bout de sa tête.</summary>
    public bool Lying
    {
        get => _lying;
        set
        {
            _lying = value;
            if (_label is not null) _label.Position = value ? new Vector3(0, 1.3f, -0.9f) : new Vector3(0, 2.15f, 0);
        }
    }

    /// <summary>En planant ou en nageant, le corps se couche vers l'avant.</summary>
    public bool Gliding, Swimming;
    private float _lean;
    /// <summary>Assis en selle : les jambes en avant, de part et d'autre du dos.</summary>
    public bool Seated;
    /// <summary>Inclinaison voulue (négative : le nez vers le bas) et hauteur du point autour duquel on bascule.</summary>
    public float Dive, DivePivot = 0.9f;
    private float _dive;
    public float Diving => _dive;
    /// <summary>De combien le corps monte et descend au rythme de son animation.</summary>
    public float Bob => _body.Position.Y;
    /// <summary>Fée-dragon : de 0 (ailes rangées, à pied) à 1 (déployées) ; −1 avant la première image.</summary>
    private float _spread = -1;

    public CreatureView(Species species, string? name = null, int id = 0, int? variant = null, int worn = 0)
    {
        _worn = species == Species.Veilleur ? worn : 0;
        var wanted = variant ?? id;
        _variant = species == Species.Veilleur && Lumera.Core.Skin.From(wanted) is not null ? wanted : Creatures.LookOf(species, wanted);
        _model = _worn == 0 ? Creatures.Get(species, _variant) : Creatures.Dressed(_variant, Lumera.Core.Worn.From(_worn));
        // Chacun démarre à un moment différent de son animation.
        _time = id * 1.37;
        AddChild(_recoil);
        _recoil.AddChild(_leaning);
        _leaning.AddChild(_body);
        // Dans l'ordre des membres, un porteur est toujours créé avant ce qu'il porte.
        foreach (var (limb, pivot) in _model.Pivots.OrderBy(p => p.Key))
        {
            var parent = Creatures.Parent(limb);
            var node = new Node3D { Position = Vec(pivot) - (parent is { } p ? Vec(_model.Pivots[p]) : Vector3.Zero) };
            _limbs[limb] = node;
            (parent is { } over ? _limbs[over] : _body).AddChild(node);
        }
        // Les veilleurs portent chacun une couleur du réseau de Lumera.
        int[] threads = [0x38E8D0, 0x9B6CFF, 0x4AA8FF];
        var thread = species == Species.Veilleur ? id % threads.Length : -1;
        foreach (var (limb, node) in _limbs)
        foreach (var glow in (bool[])[false, true])
            if (Mesh(species, _variant, _worn, limb, glow, thread < 0 ? null : threads[thread]) is { } mesh)
            {
                var part = new MeshInstance3D { Mesh = mesh };
                // Un géant se voit de loin, et son ombre coûterait trop cher.
                if (species == Species.GolemMontagne)
                    (part.MaterialOverride, part.CastShadow) = (glow ? FarShining : Far, GeometryInstance3D.ShadowCastingSetting.Off);
                if (glow && Creatures.IsLegend(species)) part.MaterialOverride = _motifs ??= Paint();
                node.AddChild(part);
            }
        if (Creatures.IsLegend(species)) AddChild(_motes = Motes(species));
        if (name is not null)
            AddChild(_label = new Label3D
            {
                Text = name,
                Position = new Vector3(0, 2.15f, 0),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 48,
                PixelSize = 0.005f,
                Modulate = Rgb(threads[id % threads.Length]),
            });
    }

    private static readonly StandardMaterial3D Red = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoColor = new Color(1, 0.1f, 0.1f, 0.6f),
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    /// <summary>Un coup reçu : elle rougit, sursaute et se couche un instant dans cette direction (du monde).</summary>
    public void Struck(Vector3 away)
    {
        _away = away.Rotated(Vector3.Up, -Rotation.Y);
        _struck = 0;
        Tint(Red);
    }

    private (int Level, Species Mount) _bond;
    private readonly List<MeshInstance3D> _marks = [];
    private static readonly Dictionary<(Species, int, int, int, Species), List<(Limb, ArrayMesh)>> Marks = [];

    /// <summary>
    /// Les motifs du lien, au cran donné (0 : aucun). Pour un veilleur, mount est la bête à laquelle il est lié.
    /// </summary>
    public void SetBond(int level, Species mount)
    {
        if (_bond == (level, mount)) return;
        _bond = (level, mount);
        foreach (var old in _marks) old.QueueFree();
        _marks.Clear();
        if (level <= 0) return;
        foreach (var (limb, mesh) in BondMeshes(level, mount))
        {
            if (!_limbs.TryGetValue(limb, out var node)) continue;
            var part = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            node.AddChild(part);
            _marks.Add(part);
        }
    }

    // Calculés une fois par bête et par cran.
    private List<(Limb, ArrayMesh)> BondMeshes(int level, Species mount)
    {
        var key = (_model.Species, _variant, _worn, level, mount);
        if (Marks.TryGetValue(key, out var known)) return known;
        var quads = _model.Species == Species.Veilleur ? BondMarks.OnRider(_model, mount, level) : BondMarks.OnMount(_model, level);
        return Marks[key] = quads.GroupBy(q => q.Limb).Select(g =>
        {
            var pivot = Vec(_model.Pivots[g.Key]);
            return (g.Key, BondGlow.Mesh(g.Select(q => (Vec(q.A) - pivot, Vec(q.B) - pivot, Vec(q.C) - pivot, Vec(q.D) - pivot, q.Color)).ToList())!);
        }).ToList();
    }

    /// <summary>En pleine lumière, même la nuit : pour le portrait dans les menus.</summary>
    public void FullLight()
    {
        var paint = Paint();
        foreach (var limb in _limbs.Values)
        foreach (var part in limb.GetChildren().OfType<MeshInstance3D>())
            part.MaterialOverride = paint;
    }

    private void Tint(Material? overlay)
    {
        foreach (var limb in _limbs.Values)
        foreach (var part in limb.GetChildren().OfType<MeshInstance3D>())
            part.MaterialOverlay = overlay;
    }

    /// <summary>
    /// Morte : la posture de chute, les membres qui se relâchent, puis le corps qui devient transparent.
    /// </summary>
    public void Die(Corpse pose, double delta)
    {
        _struck += delta;
        if (_struck > 0.25) Tint(null);
        _recoil.Position = new Vector3(pose.Side, pose.Lift, 0);
        _recoil.Rotation = new Vector3(pose.Pitch, 0, pose.Roll);
        _recoil.Scale = Vector3.One * pose.Shrink;
        var blend = (float)Math.Min(1, delta * 7);
        foreach (var (limb, node) in _limbs)
        {
            var rest = Creatures.Pose(_model.Species, limb, Anim.Repos, 0);
            // La tête retombe.
            var droop = limb == Limb.Head ? -0.4f : 0;
            node.Rotation = node.Rotation.Lerp(new Vector3(rest.Pitch + droop, rest.Yaw, rest.Roll), blend);
            foreach (var part in node.GetChildren().OfType<MeshInstance3D>()) part.Transparency = pose.Fade;
        }
    }

    /// <summary>Les lucioles qui montent d'une légendaire pendant qu'elle s'éveille.</summary>
    private static CpuParticles3D Motes(Species species)
    {
        var color = species switch
        {
            Species.FeeDragonAncestrale => 0xFFB0F0, Species.DrakeAncestral => 0xFFA040,
            Species.BasilicAncestral => 0x90FFE8, _ => 0x60E8FF,
        };
        var glow = Paint();
        glow.AlbedoColor = Rgb(color);
        glow.VertexColorUseAsAlbedo = false;
        return new CpuParticles3D
        {
            Mesh = new BoxMesh { Size = Vector3.One * 0.14f, Material = glow },
            Amount = 140,
            Lifetime = 3.2,
            Preprocess = 2,
            Emitting = false,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(4.5f, 1.2f, 9),
            Position = new Vector3(0, 4, 0),
            Direction = Vector3.Up,
            Spread = 25,
            InitialVelocityMin = 0.6f,
            InitialVelocityMax = 1.8f,
            Gravity = new Vector3(0, 0.3f, 0),
            ScaleAmountMin = 0.4f,
            ScaleAmountMax = 1.3f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    /// <summary>Test (portrait) : ouvre la mâchoire de cet angle.</summary>
    public void OpenJaw(float angle)
    {
        if (_limbs.TryGetValue(Limb.Jaw, out var jaw)) jaw.Rotation = new Vector3(-angle, 0, 0);
    }

    /// <summary>Secondes restantes du coup qu'on voit partir.</summary>
    private double _swing;

    /// <summary>Le bras droit se lève et frappe.</summary>
    public void Swing() => _swing = SwingSeconds;

    private const double SwingSeconds = 0.3;

    public void Animate(Anim anim, double delta, bool young = false)
    {
        _swing -= delta;
        if (_struck < 1)
        {
            _struck = Math.Min(1, _struck + delta / 0.28);
            var push = Mathf.Sin((float)Math.Sqrt(_struck) * Mathf.Pi);
            _recoil.Position = Vector3.Up * (0.12f * push);
            _recoil.Rotation = new Vector3(_away.Z * 0.22f * push, 0, -_away.X * 0.22f * push);
            if (_struck >= 0.7) Tint(null);
        }
        Scale = Vector3.One * (young ? 0.6f : 1);
        _time += delta;
        // Transitions douces d'une animation à l'autre, puis la pose exacte : sinon les pieds patinent.
        _since = anim == _anim ? _since + delta : 0;
        _anim = anim;
        var blend = _since > 0.4 ? 1 : (float)Math.Min(1, delta * 10);
        var legend = Creatures.IsLegend(_model.Species);
        var up = legend ? Creatures.LegendLift(_model.Species, anim, _time, Wake) : Creatures.Lift(_model.Species, anim, _time);
        _body.Position = _body.Position.Lerp(new Vector3(0, up, 0), blend);
        if (legend)
        {
            var lit = 0.38f + 0.62f * Creatures.Kindled(Wake);
            // Éveillés, ils battent doucement, comme un souffle.
            lit *= 1 - 0.12f * Creatures.Kindled(Wake) * (0.5f + 0.5f * Mathf.Sin((float)_time * 2.2f));
            if (_motifs is not null) _motifs.AlbedoColor = new Color(lit, lit, lit);
            if (_motes is not null) _motes.Emitting = Wake is > 0.08f and < 0.995f;
        }
        // Planant ou nageant, le corps pivote autour du bassin.
        _lean = Mathf.MoveToward(_lean, Gliding ? 1.15f : Swimming ? 1.3f : 0, (float)delta * 4);
        _dive = Mathf.MoveToward(_dive, Dive, (float)delta * 2.2f);
        var turn = new Basis(Vector3.Right, _dive - _lean);
        var hips = new Vector3(0, DivePivot, 0);
        // Les ailes se rangent (ou se déploient) en une demi-seconde.
        var folds = _model.Species == Species.FeeDragon;
        if (folds)
        {
            var open = anim is Anim.Vol or Anim.Fuite ? 1f : 0f;
            _spread = _spread < 0 ? open : Mathf.MoveToward(_spread, open, (float)delta * 1.8f);
        }
        _leaning.Transform = new Transform3D(turn, hips - turn * hips);
        foreach (var (limb, node) in _limbs)
        {
            var pose = legend ? Creatures.LegendPose(_model.Species, limb, anim, _time, Wake) : Creatures.Pose(_model.Species, limb, anim, _time);
            if (legend && limb == Limb.Neck2)
            {
                // Les paupières se relèvent.
                var shut = 1 - Creatures.EyesOpen(Wake);
                node.Visible = shut > 0.02f;
                node.Scale = new Vector3(1, Math.Max(0.02f, shut), 1);
                node.Rotation = Vector3.Zero;
                continue;
            }
            node.Visible = Creatures.Visible(_model.Species, limb, folds ? _spread > 0.15f ? Anim.Vol : Anim.Repos : anim);
            // Le bras qui tient quelque chose se relève un peu devant.
            var lift = limb == Limb.ArmR && _item is not null ? 0.45f : 0;
            var wanted = new Vector3(pose.Pitch * (lift > 0 ? 0.4f : 1) + lift, pose.Yaw, pose.Roll);
            // Le bras armé se tend pour viser, ou monte le pavois.
            if (limb == Limb.ArmR && _item is not null && Stance != 0) wanted = new Vector3(Stance == 1 ? 1.5f : 1.0f, 0, 0);
            // Couché dans l'eau, on relève la tête pour voir devant.
            if (limb == Limb.Head && Swimming) wanted.X += 0.8f;
            if (Seated && limb is Limb.LegFL or Limb.LegFR) wanted = new Vector3(1.45f, 0, limb == Limb.LegFL ? -0.38f : 0.38f);
            node.Rotation = node.Rotation.Lerp(wanted, blend);
            // Un coup : le bras part de haut et retombe devant, sans lissage pour qu'on le voie venir.
            if (limb == Limb.ArmR && _swing > 0) node.Rotation = new Vector3(0.4f + 2.2f * (float)(_swing / SwingSeconds), 0, 0);
            // Pendant le rangement, les ailes se relèvent et se replient le long du dos.
            if (folds && _spread is > 0.15f and < 1 && limb is Limb.WingL or Limb.WingR or Limb.WingTipL or Limb.WingTipR)
            {
                var wing = Creatures.Pose(_model.Species, limb, Anim.Vol, _time);
                var side = limb is Limb.WingL or Limb.WingTipL ? -1f : 1f;
                var folded = limb is Limb.WingL or Limb.WingR ? new Vector3(0, -side * 1.35f, side * 0.8f) : new Vector3(0, -side * 1.9f, 0);
                node.Rotation = new Vector3(wing.Pitch, wing.Yaw, wing.Roll).Lerp(folded, 1 - (_spread - 0.15f) / 0.85f);
            }
            // Le pavois reste debout quel que soit l'angle du bras.
            // Le harpon levé, lui, pointe vers l'avant.
            if (limb == Limb.ArmR && _item is not null && (_holding == Arms.Pavois || _holding == Arms.Harpon))
                _item.Rotation = new Vector3(_holding == Arms.Pavois || Stance == 1 ? -node.Rotation.X : 0, 0, 0);
        }
    }

    /// <summary>La nuit assombrit les animaux, sauf leurs marques lumineuses.</summary>
    public static void Light(Color light, Vector4 talisman = default)
    {
        HeldPaint.AlbedoColor = light;
        Far.SetShaderParameter("lumiere", light);
        Plain.SetShaderParameter("lumiere", light);
        Plain.SetShaderParameter("talisman", talisman);
    }

    private static readonly ShaderMaterial Plain = new() { Shader = GD.Load<Shader>("res://shaders/creature.gdshader") };
    private static readonly StandardMaterial3D Shining = Paint();

    private static readonly ShaderMaterial Far = Giant(false), FarShining = Giant(true);

    private static ShaderMaterial Giant(bool glow)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/geant.gdshader") };
        material.SetShaderParameter("luit", glow);
        return material;
    }

    /// <summary>La couleur de la brume, et à partir de quelle distance elle bleuit les géants.</summary>
    public static void Haze(Color color, float begin, float end)
    {
        foreach (var material in (ReadOnlySpan<ShaderMaterial>)[Far, FarShining])
        {
            material.SetShaderParameter("brume", color);
            material.SetShaderParameter("debut", begin);
            material.SetShaderParameter("fin", end);
        }
    }

    private static StandardMaterial3D Paint() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
        // Les membranes se voient des deux côtés.
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    // Les pavés d'un membre sont fondus en une seule forme, partagée entre tous les animaux de l'espèce.
    private static readonly Dictionary<(Species, int, int, Limb, bool, int?), ArrayMesh?> Meshes = [];

    private static ArrayMesh? Mesh(Species species, int variant, int worn, Limb limb, bool glow, int? thread)
    {
        if (Meshes.TryGetValue((species, variant, worn, limb, glow, thread), out var known)) return known;
        var model = worn == 0 ? Creatures.Get(species, variant) : Creatures.Dressed(variant, Lumera.Core.Worn.From(worn));
        return Meshes[(species, variant, worn, limb, glow, thread)] =
            Merge(model.Triangles.Where(t => t.Limb == limb), Vec(model.Pivots[limb]), glow, thread);
    }

    /// <summary>Fond des triangles en une seule forme autour d'un pivot ; null s'il n'y en a aucun.</summary>
    internal static ArrayMesh? Merge(IEnumerable<Tri> tris, Vector3 pivot, bool glow, int? thread = null)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var indices = new List<int>();
        foreach (var tri in tris)
        {
            if (tri.Glow != glow) continue;
            Vector3 a = Vec(tri.A), b = Vec(tri.B), c = Vec(tri.C);
            // Ombre fixe selon l'orientation, comme pour les blocs ; ce qui luit reste uni.
            var shade = glow ? 1f : Shading.Shade(System.Numerics.Vector3.Cross(tri.B - tri.A, tri.C - tri.A));
            var color = Rgb(tri.Glow && tri.Color == 0x38E8D0 && thread is { } t ? t : tri.Color);
            var shaded = new Color(Math.Min(1, color.R * shade), Math.Min(1, color.G * shade), Math.Min(1, color.B * shade));
            foreach (var point in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                indices.Add(vertices.Count);
                vertices.Add(point - pivot);
                colors.Add(shaded);
            }
        }
        ArrayMesh? mesh = null;
        if (vertices.Count > 0)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex] = vertices.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Color] = colors.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Index] = indices.ToArray();
            mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, glow ? Shining : (Material)Plain);
        }
        return mesh;
    }

    private static Color Rgb(int c) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
    private static Vector3 Vec(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
}
