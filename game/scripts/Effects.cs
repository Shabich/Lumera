using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Petits effets : éclats de blocs, étincelles d'un coup, fissures.</summary>
public sealed partial class Effects : Node3D
{
    // Quelques jets réutilisés tour à tour : jamais plus, même en tapant vite.
    private readonly CpuParticles3D[] _bursts = new CpuParticles3D[8];
    private int _next;
    private readonly MeshInstance3D _cracks;
    private readonly StandardMaterial3D[] _stages = new StandardMaterial3D[Cracks.Stages];

    public Effects()
    {
        var cube = Chip(0.085f);
        for (var i = 0; i < _bursts.Length; i++) AddChild(_bursts[i] = Burst(cube, 10, 0.55));
        for (var i = 0; i < _stages.Length; i++) _stages[i] = CrackPaint(Cracks.Mask(i));
        // Une boîte à peine plus grande que le bloc, chaque face montrant tout le dessin.
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        const float a = -0.002f, b = 1.002f;
        void Face(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            foreach (var (p, uv) in new[] { (p0, new Vector2(0, 1)), (p3, new Vector2(0, 0)), (p2, new Vector2(1, 0)), (p0, new Vector2(0, 1)), (p2, new Vector2(1, 0)), (p1, new Vector2(1, 1)) })
            {
                st.SetUV(uv);
                st.AddVertex(p);
            }
        }
        Face(new(a, a, b), new(b, a, b), new(b, b, b), new(a, b, b));
        Face(new(b, a, a), new(a, a, a), new(a, b, a), new(b, b, a));
        Face(new(a, a, a), new(a, a, b), new(a, b, b), new(a, b, a));
        Face(new(b, a, b), new(b, a, a), new(b, b, a), new(b, b, b));
        Face(new(a, b, b), new(b, b, b), new(b, b, a), new(a, b, a));
        Face(new(a, a, a), new(b, a, a), new(b, a, b), new(a, a, b));
        _cracks = new MeshInstance3D { Mesh = st.Commit(), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_cracks);
    }

    private static StandardMaterial3D CrackPaint(bool[] mask)
    {
        var image = Image.CreateEmpty(Cracks.Size, Cracks.Size, false, Image.Format.Rgba8);
        for (var y = 0; y < Cracks.Size; y++)
        for (var x = 0; x < Cracks.Size; x++)
            if (mask[y * Cracks.Size + x])
                image.SetPixel(x, y, new Color(0.04f, 0.03f, 0.08f, 0.75f));
        return new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoTexture = ImageTexture.CreateFromImage(image),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
        };
    }

    public void ShowCracks(BlockPos block, double progress)
    {
        _cracks.Position = new Vector3(block.X, block.Y, block.Z);
        _cracks.MaterialOverride = _stages[Cracks.Stage(progress)];
        _cracks.Visible = true;
    }

    public void HideCracks() => _cracks.Visible = false;

    /// <summary>Un petit cube dont la couleur est donnée par le jet.</summary>
    public static BoxMesh Chip(float size) => new()
    {
        Size = Vector3.One * size,
        Material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
        },
    };

    public static CpuParticles3D Burst(Mesh chip, int amount, double life) => new()
    {
        Mesh = chip,
        Amount = amount,
        Lifetime = life,
        OneShot = true,
        Explosiveness = 1,
        Emitting = false,
        LocalCoords = false,
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
        EmissionSphereRadius = 0.12f,
        Spread = 70,
        Gravity = new Vector3(0, -12, 0),
        ScaleAmountMin = 0.5f,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    /// <summary>Fait jaillir des éclats depuis un point, plutôt dans la direction donnée.</summary>
    public void Spray(Vector3 at, Vector3 towards, Color color, float speed = 2.5f, float size = 1)
    {
        var burst = _bursts[_next = (_next + 1) % _bursts.Length];
        burst.Position = at;
        burst.Direction = (towards + Vector3.Up * 0.6f).Normalized();
        (burst.InitialVelocityMin, burst.InitialVelocityMax) = (speed * 0.5f, speed);
        (burst.ScaleAmountMin, burst.ScaleAmountMax) = (size * 0.5f, size);
        burst.Color = color;
        burst.Restart();
    }

    private static readonly Dictionary<Tile, Color> Tints = [];

    public static Color Tint(Tile tile)
    {
        if (!Tints.TryGetValue(tile, out var color))
            Tints[tile] = color = Rgb(Textures.Average(Textures.Draw(tile).Color));
        return color;
    }

    public static Color Rgb(int c) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
}
