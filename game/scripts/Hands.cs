using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le bras du joueur et ce qu'il tient, vus à la première personne.</summary>
public sealed partial class Hands : Node3D
{
    private readonly BlockMaterials _materials;
    private readonly StandardMaterial3D _paint = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
    };
    private readonly Node3D _holder = new();
    private MeshInstance3D _arm;
    /// <summary>Rang du plastron porté : la manche le montre.</summary>
    private int _chest;
    private Node3D? _item;
    /// <summary>L'objet tenu est enchanté : un reflet passe dessus.</summary>
    public bool Enchanted;
    private double _shimmer;
    private readonly StandardMaterial3D _shine = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
    };
    private int _shown = -1;
    /// <summary>L'arme est bandée (et de combien), ou le pavois est levé.</summary>
    public bool Aiming, Guard;
    public float Charge;
    private float _aim, _raised;
    private Node3D? _nocked;
    private double _swing = 1, _raise = 1, _walk, _eat = 1;
    private float _pace;

    public const double EatSeconds = 1.2;
    /// <summary>Le champ de vision de la caméra : les mains gardent la même place à l'écran quel qu'il soit.</summary>
    public float Fov = 75;
    private int _eaten, _bites;
    private bool _drinking;
    private readonly CpuParticles3D _crumbs;
    /// <summary>Appelé à chaque bouchée ou gorgée.</summary>
    public Action? Chew;
    public bool Eating => _eat < 1;

    /// <summary>Change la manche quand on change de plastron.</summary>
    public void Wear(int chest)
    {
        if (chest == _chest) return;
        _chest = chest;
        var old = _arm;
        _arm = Arm();
        _marks = null;
        ShowMarks();
        _arm.Transform = old.Transform;
        _arm.Visible = old.Visible;
        AddChild(_arm);
        old.QueueFree();
    }

    private (int Level, Species Mount) _bond;
    private MeshInstance3D? _marks;

    /// <summary>Les motifs du lien sur le bras ; 0 : aucun.</summary>
    public void SetBond(int level, Species mount)
    {
        if (_bond == (level, mount)) return;
        _bond = (level, mount);
        _marks?.QueueFree();
        _marks = null;
        ShowMarks();
    }

    private void ShowMarks()
    {
        const float Width = 0.0095f;
        var quads = new List<(Vector3, Vector3, Vector3, Vector3, int)>();
        foreach (var mark in BondMarks.OnArm(_bond.Mount, _bond.Level))
        {
            // La tranche 0 est au bout de la main ; le reste remonte vers l'épaule.
            var z = -0.1f + mark.Along * BondMarks.ArmStep;
            // La moitié de l'épaisseur à cet endroit : main, bracelet, manche ou brassard.
            var half = _chest > 0 && z is > 0.01f and < 0.19f ? 0.0525f
                : z < -0.006f ? 0.033f : z < 0.018f ? 0.036f : 0.041f;
            half += 0.0007f;
            var across = (mark.Across - BondMarks.ArmColumns / 2f) * Width * (half / 0.041f);
            var next = across + Width * (half / 0.041f);
            Vector3 At(float u, float w) => mark.Face switch
            {
                0 => new(u, half, w), 1 => new(-half, u, w), 2 => new(half, u, w), _ => new(u, -half, w),
            };
            var end = z + BondMarks.ArmStep;
            quads.Add((At(across, z), At(next, z), At(next, end), At(across, end), mark.Color));
        }
        if (BondGlow.Mesh(quads) is not { } mesh) return;
        _marks = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _arm.AddChild(_marks);
    }

    public Hands(BlockMaterials materials)
    {
        _materials = materials;
        _arm = Arm();
        AddChild(_arm);
        AddChild(_holder);
        // Les miettes tombent de la bouche, devant les yeux.
        _crumbs = Effects.Burst(Effects.Chip(0.009f), 6, 0.35);
        _crumbs.LocalCoords = true;
        _crumbs.Position = new Vector3(0.02f, -0.13f, -0.3f);
        _crumbs.Direction = Vector3.Up;
        _crumbs.EmissionSphereRadius = 0.035f;
        _crumbs.Gravity = new Vector3(0, -1.6f, 0);
        (_crumbs.InitialVelocityMin, _crumbs.InitialVelocityMax) = (0.1f, 0.3f);
        AddChild(_crumbs);
    }

    /// <summary>Un coup : casser, poser, utiliser. Rien ne recommence tant que le précédent n'est pas fini à moitié.</summary>
    public void Swing()
    {
        if (_swing > 0.55 && !Eating) _swing = 0;
    }

    /// <summary>Porte l'objet à la bouche ; il reste dans la main jusqu'à la fin, même si c'était le dernier.</summary>
    public void Eat(int item, bool drink, Color crumbs)
    {
        (_eaten, _drinking, _eat, _bites, _swing) = (item, drink, 0, 0, 1);
        _crumbs.Color = crumbs;
        Hold(item);
    }

    public void StopEating() => _eat = 1;

    public void Update(double delta, int item, float speed, Color light)
    {
        if (Eating) item = _eaten;
        // Changer d'objet : la main descend, puis remonte avec le nouveau.
        if (item != _shown)
        {
            _raise = Math.Max(0, _raise - delta * 9);
            if (_raise <= 0 || _shown < 0) Hold(item);
        }
        else _raise = Math.Min(1, _raise + delta * 7);
        // La masse et la faux s'abattent lentement, la dague pique vite.
        _swing = Math.Min(1, _swing + delta * (item switch { Arms.Masse => 1.7, Arms.Faux => 2.4, Arms.Dague => 6, _ => 3.6 }));
        _eat = Math.Min(1, _eat + delta / EatSeconds);
        // Quatre bouchées (ou gorgées), une fois la main arrivée à la bouche.
        if (Eating && _bites < 4 && _eat >= 0.2 + _bites * 0.19)
        {
            _bites++;
            Chew?.Invoke();
            if (!_drinking) _crumbs.Restart();
        }
        _pace = Mathf.MoveToward(_pace, Math.Clamp(speed / 4.3f, 0, 1.4f), (float)delta * 6);
        _walk += delta * 9 * _pace;
        _paint.AlbedoColor = light;
        _shimmer += delta;
        if (_item?.GetChildOrNull<MeshInstance3D>(0) is { } part)
        {
            var glow = 0.14f + 0.1f * Mathf.Sin((float)_shimmer * 2.4f);
            _shine.AlbedoColor = new Color(0.62f, 0.42f, 1f, glow);
            part.MaterialOverlay = Enchanted && !Eating ? _shine : null;
        }

        var bob = new Vector3(Mathf.Cos((float)_walk) * 0.018f, -Mathf.Abs(Mathf.Sin((float)_walk)) * 0.022f, 0) * _pace;
        bob.Y -= (1 - (float)_raise) * 0.6f;
        // Le coup, comme dans les jeux de blocs : vite au départ, puis on revient.
        var swing = (float)_swing;
        var quick = Mathf.Sqrt(swing);
        var reach = Mathf.Sin(quick * Mathf.Pi);
        var lift = Mathf.Sin(quick * Mathf.Tau);
        var push = Mathf.Sin(swing * Mathf.Pi);
        var late = Mathf.Sin(swing * swing * Mathf.Pi);

        // Les places sont comptées en blocs devant les yeux ; on les ramène près de la caméra (ce qui ne change rien à l'image).
        var wide = 0.5f * Mathf.Tan(Mathf.DegToRad(Fov) / 2) / Mathf.Tan(Mathf.DegToRad(35));
        var view = new Transform3D(Basis.FromScale(new Vector3(wide, wide, 0.5f)), Vector3.Zero);

        _arm.Visible = _item is null;
        if (_item is null)
        {
            // Main vide : le bras monte du coin bas droit, et le poing part vers le milieu.
            var hand = At(0.64f - 0.3f * reach, -0.6f + 0.4f * lift, -0.72f - 0.4f * push) * At(bob.X, bob.Y, 0)
                * Turn(Vector3.Up, 45 + 70 * reach) * Turn(Vector3.Back, -20 * late)
                * At(-1, 3.6f, 3.5f) * Turn(Vector3.Back, 120) * Turn(Vector3.Right, 200) * Turn(Vector3.Up, -135) * At(5.6f, 0, 0);
            _arm.Transform = view * hand * ArmShape;
            return;
        }

        // Un objet en main : il se tient à droite et s'abat de haut en bas.
        var held = At(-0.4f * reach, 0.2f * lift, -0.2f * push) * At(0.56f + bob.X, -0.52f + bob.Y, -0.72f)
            * Turn(Vector3.Up, 45 - 20 * late) * Turn(Vector3.Back, -20 * reach) * Turn(Vector3.Right, -80 * reach) * Turn(Vector3.Up, -45);
        if (Eating)
        {
            // Monte à la bouche, y reste, puis redescend.
            var near = Mathf.SmoothStep(0, 0.2f, (float)_eat) * (1 - Mathf.SmoothStep(0.85f, 1, (float)_eat));
            var mouth = new Vector3(0.14f, -0.36f, -0.66f);
            // Manger : de petits coups répétés. Boire : on penche de plus en plus.
            if (!_drinking) mouth.Y += Mathf.Sin((float)(_eat - 0.2) / 0.19f * Mathf.Tau) * 0.035f;
            var tilt = _drinking
                ? Turn(Vector3.Up, 40) * Turn(Vector3.Back, 30 + 40 * (float)_eat)
                : Turn(Vector3.Up, 55) * Turn(Vector3.Right, 10) * Turn(Vector3.Back, 25);
            held = held.InterpolateWith(new Transform3D(tilt.Basis, mouth), near);
        }
        // Les postures d'arme : on glisse vers elles, et on en revient.
        _aim = Mathf.MoveToward(_aim, Aiming ? 1 : 0, (float)delta * 7);
        _raised = Mathf.MoveToward(_raised, Guard ? 1 : 0, (float)delta * 9);
        if (_aim > 0)
        {
            var pose = item switch
            {
                // L'arc se lève à droite du viseur, sans le cacher, et recule à mesure qu'on le bande.
                Arms.Arc => At(0.36f, -0.3f, -0.72f + 0.08f * Charge),
                // Le harpon se lève, pointe en avant.
                Arms.Harpon => At(0.42f, -0.18f, -0.62f + 0.12f * Charge) * Turn(Vector3.Right, -48) * Turn(Vector3.Up, 6),
                _ => At(0.46f + 0.06f * Charge, -0.32f, -0.68f + 0.08f * Charge) * Turn(Vector3.Right, 20 * Charge),
            };
            held = held.InterpolateWith(pose, Mathf.SmoothStep(0, 1, _aim));
        }
        // Le pavois se plante devant, sans cacher ce qu'on vise.
        if (_raised > 0) held = held.InterpolateWith(At(0.33f, -0.47f, -0.68f) * Turn(Vector3.Up, 16), Mathf.SmoothStep(0, 1, _raised));
        _holder.Transform = view * held;
        Nock(item, view * held);
    }

    /// <summary>La flèche posée sur la corde pendant qu'on bande l'arc.</summary>
    private void Nock(int item, Transform3D hand)
    {
        if (_nocked is null)
        {
            AddChild(_nocked = FlyingModel.Build(Arms.Arc, _materials));
        }
        _nocked.Visible = item == Arms.Arc && Aiming && _item is not null;
        if (_nocked.Visible) _nocked.Transform = hand * At(-0.04f, 0.06f, -0.2f + 0.16f * Charge) * Turn(Vector3.Up, 38) * Turn(Vector3.Right, 6).ScaledLocal(Vector3.One * 0.42f);
    }

    private static Transform3D At(float x, float y, float z) => new(Basis.Identity, new Vector3(x, y, z));
    private static Transform3D Turn(Vector3 axis, float degrees) => new(new Basis(axis, Mathf.DegToRad(degrees)), Vector3.Zero);

    /// <summary>Met notre avant-bras (main vers -Z) aux mesures d'un bras de quatre pixels sur douze.</summary>
    private static readonly Transform3D ArmShape = new(
        new Basis(new Vector3(3.38f, 0, 0), new Vector3(0, 0, 3.38f), new Vector3(0, -2.219f, 0)),
        new Vector3(-0.375f, 0.238f * 2.219f, 0));

    private void Hold(int item)
    {
        _shown = item;
        _item?.QueueFree();
        _item = null;
        if (item <= 0) return;
        _item = HeldModel.Build(item, _materials, _paint);
        _holder.AddChild(_item);
    }

    /// <summary>Un avant-bras cubique : la peau, la manche des veilleurs et son bracelet de lueur.</summary>
    private MeshInstance3D Arm()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var random = new Random(7);
        void Part(Vector3 size, float back, Color color)
        {
            var half = size / 2;
            var centre = new Vector3(0, 0, back);
            // Chaque face est découpée en « pixels » aux teintes voisines.
            void Face(Vector3 normal, Vector3 u, Vector3 v, float shade)
            {
                var origin = centre + normal * (normal.Abs() * half).Length() - u * (u.Abs() * half).Length() - v * (v.Abs() * half).Length();
                int nu = Math.Max(1, Mathf.RoundToInt((u.Abs() * size).Length() / 0.0165f));
                int nv = Math.Max(1, Mathf.RoundToInt((v.Abs() * size).Length() / 0.0165f));
                var du = u * (u.Abs() * size).Length() / nu;
                var dv = v * (v.Abs() * size).Length() / nv;
                for (var j = 0; j < nv; j++)
                for (var i = 0; i < nu; i++)
                {
                    var p = origin + du * i + dv * j;
                    var tone = shade * (0.94f + random.Next(4) * 0.035f);
                    HeldModel.Quad(st, p, p + du, p + du + dv, p + dv, new Color(color.R * tone, color.G * tone, color.B * tone));
                }
            }
            Face(Vector3.Back, Vector3.Right, Vector3.Up, 0.9f);
            Face(Vector3.Forward, Vector3.Left, Vector3.Up, 0.8f);
            Face(Vector3.Left, Vector3.Back, Vector3.Up, 0.82f);
            Face(Vector3.Right, Vector3.Forward, Vector3.Up, 0.7f);
            Face(Vector3.Up, Vector3.Right, Vector3.Forward, 1.08f);
            Face(Vector3.Down, Vector3.Right, Vector3.Back, 0.6f);
        }
        Part(new Vector3(0.066f, 0.066f, 0.1f), -0.05f, new Color("e3a57c"));   // la main
        Part(new Vector3(0.072f, 0.072f, 0.022f), 0.008f, new Color("5ff5dc")); // le bracelet
        Part(new Vector3(0.082f, 0.082f, 0.22f), 0.128f, new Color("2f4a63"));  // la manche
        // Le plastron : brassard de cuir, de lunargent ou d'écaille par-dessus la manche.
        if (_chest > 0)
        {
            var (main, edge) = _chest switch
            {
                1 => (new Color("8a5834"), new Color("d9b060")),
                2 => (new Color("8ea8cc"), new Color("eef6ff")),
                _ => (new Color("a42434"), new Color("e0ac48")),
            };
            Part(new Vector3(0.096f, 0.096f, 0.15f), 0.11f, main);
            foreach (var at in (float[])[0.035f, 0.185f]) Part(new Vector3(0.102f, 0.102f, 0.016f), at, edge);
            // Une arête, une couture ou des écailles sur le dessus.
            for (var i = 0; i < (_chest == 2 ? 1 : 4); i++)
                Part(new Vector3(_chest == 1 ? 0.012f : 0.024f, 0.104f, _chest == 2 ? 0.14f : 0.018f), _chest == 2 ? 0.11f : 0.064f + i * 0.031f,
                    _chest == 3 && i % 2 == 0 ? new Color("ff8a3a") : edge);
        }
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, _paint);
        return new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }
}
