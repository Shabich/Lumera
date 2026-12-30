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
    private readonly Node3D _arm = new(), _holder = new();
    private Node3D? _item;
    private int _shown = -1;
    private double _swing = 1, _raise = 1, _walk, _eat = 1;
    private float _pace;

    public const double EatSeconds = 1.2;
    /// <summary>Comment l'avant-bras est dressé et tourné, en degrés.</summary>
    public const float ArmUp = 36, ArmSide = 10;
    private int _eaten, _bites;
    private bool _drinking;
    private readonly CpuParticles3D _crumbs;
    /// <summary>Appelé à chaque bouchée ou gorgée.</summary>
    public Action? Chew;
    public bool Eating => _eat < 1;

    public Hands(BlockMaterials materials)
    {
        _materials = materials;
        AddChild(_arm);
        _arm.AddChild(Arm());
        _arm.AddChild(_holder);
        _arm.Scale = Vector3.One * 0.88f;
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
        _swing = Math.Min(1, _swing + delta * 3.6);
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

        var bob = new Vector3(Mathf.Cos((float)_walk) * 0.009f, -Mathf.Abs(Mathf.Sin((float)_walk)) * 0.011f, 0) * _pace;
        var place = new Vector3(0.23f, -0.17f - (1 - (float)_raise) * 0.22f, -0.32f) + bob;
        // Le coup : le coude reste en arrière et c'est le bout du bras qui balaie, vite au départ.
        var swing = (float)_swing;
        var quick = Mathf.Sqrt(swing);
        var reach = Mathf.Sin(quick * Mathf.Pi);
        var push = Mathf.Sin(swing * Mathf.Pi);
        var late = Mathf.Sin(swing * swing * Mathf.Pi);
        Vector3 turn;
        if (_item is null)
        {
            // Main vide : un coup de poing vers le milieu de l'écran.
            place += new Vector3(-0.13f * reach, 0.06f * reach, -0.11f * push);
            turn = new Vector3(Mathf.DegToRad(-8) * push, Mathf.DegToRad(48) * reach, Mathf.DegToRad(-20) * late);
        }
        else
        {
            // Un objet en main : on l'abat de haut en bas.
            place += new Vector3(-0.12f * reach, 0.05f * reach, -0.06f * push);
            turn = new Vector3(Mathf.DegToRad(-40) * reach, Mathf.DegToRad(-18) * late, Mathf.DegToRad(-18) * reach);
        }
        var elbow = new Vector3(0, 0, 0.14f) * _arm.Scale.X;
        place += elbow - Basis.FromEuler(turn) * elbow;
        if (Eating)
        {
            // Monte à la bouche, y reste, puis redescend.
            var near = Mathf.SmoothStep(0, 0.2f, (float)_eat) * (1 - Mathf.SmoothStep(0.85f, 1, (float)_eat));
            var mouth = new Vector3(0.09f, -0.18f, -0.28f);
            // Manger : de petits coups répétés. Boire : on penche de plus en plus.
            if (!_drinking) mouth.Y += Mathf.Sin((float)(_eat - 0.2) / 0.19f * Mathf.Tau) * 0.018f;
            place = place.Lerp(mouth, near);
            var tilt = _drinking ? new Vector3(0.45f + 0.5f * (float)_eat, 0.35f, 0.3f) : new Vector3(0.2f, 0.55f, 0);
            turn = turn.Lerp(tilt, near);
        }
        _arm.Position = place;
        _arm.Rotation = turn;
    }

    private void Hold(int item)
    {
        _shown = item;
        _item?.QueueFree();
        _item = null;
        if (item <= 0) return;
        _item = HeldModel.Build(item, _materials, _paint);
        // Au creux du poing.
        _item.Position = new Vector3(-0.01f, 0.028f, -0.045f);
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
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, _paint);
        // L'avant-bras part du coin de l'écran et pointe vers le centre.
        return new MeshInstance3D
        {
            Mesh = mesh, RotationDegrees = new Vector3(ArmUp, ArmSide, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }
}
