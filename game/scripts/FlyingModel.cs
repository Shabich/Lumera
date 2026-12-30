using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les projectiles à l'écran : l'icône en volume, orientée dans le sens du vol.</summary>
public static class FlyingModel
{
    private static readonly StandardMaterial3D Paint = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
    };

    public static void Light(Color light) => Paint.AlbedoColor = light;

    /// <summary>La diagonale de l'icône couchée sur -Z (le sens du vol) ; <paramref name="side"/> : vers où est son « haut ».</summary>
    public static Basis Lay(Vector3 forward, Vector3 side)
    {
        const float H = 0.70710678f;
        var icon = new Basis(new Vector3(H, H, 0), new Vector3(-H, H, 0), Vector3.Back);
        return new Basis(forward, side, forward.Cross(side)) * icon.Transposed();
    }

    public static Node3D Build(int weapon, BlockMaterials materials)
    {
        var root = new Node3D();
        var spin = new Node3D { Name = "tour" };
        root.AddChild(spin);
        var kind = Arms.Of(weapon)!.Kind;
        if (kind == ArmKind.Staff)
        {
            var color = new Color("8fe8ff");
            spin.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.14f, 0.14f, 0.7f) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = color, EmissionEnabled = true, Emission = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            return root;
        }
        var item = kind switch { ArmKind.Bow => Arms.Fleche, ArmKind.Sling => Arms.Galet, ArmKind.Blowpipe => Arms.Dard, _ => weapon };
        var mesh = HeldModel.Sprite(Textures.Draw(Items.Get(item).Icon).Color, false, Paint).Item1;
        void Add(Basis basis, float scale) => spin.AddChild(new MeshInstance3D
        {
            Mesh = mesh, Basis = basis.Scaled(Vector3.One * scale), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        switch (kind)
        {
            // Deux plans croisés le long du vol : la hampe se voit de partout.
            case ArmKind.Bow or ArmKind.Harpoon or ArmKind.Blowpipe:
                var scale = kind == ArmKind.Harpoon ? 1.5f : kind == ArmKind.Blowpipe ? 0.45f : 0.75f;
                Add(Lay(Vector3.Forward, Vector3.Up), scale);
                Add(Lay(Vector3.Forward, Vector3.Right), scale);
                break;
            // Le volant file à plat.
            case ArmKind.Disc:
                Add(new Basis(Vector3.Right, -Mathf.Pi / 2), 0.75f);
                break;
            default:
                Add(Basis.Identity, kind == ArmKind.Sling ? 0.32f : 0.55f);
                break;
        }
        return root;
    }

    public static void Orient(Node3D node, ArmKind kind, Vector3 speed, bool stuck, double delta)
    {
        var spin = node.GetChild<Node3D>(0);
        if (kind == ArmKind.Disc) spin.RotateY((float)delta * 18);
        else if (kind is ArmKind.Pot or ArmKind.Sling)
        {
            spin.RotateY((float)delta * 7);
            spin.RotateObjectLocal(Vector3.Back, (float)delta * 9);
        }
        else if (speed.LengthSquared() > 0.01f)
        {
            // Le harpon qui revient garde la pointe vers le large.
            var forward = speed.Normalized();
            if (kind == ArmKind.Harpoon && !stuck && node.HasMeta("parti") && forward.Dot(node.GetMeta("parti").AsVector3()) < 0) forward = -forward;
            else if (!node.HasMeta("parti")) node.SetMeta("parti", forward);
            var up = Mathf.Abs(forward.Y) > 0.99f ? Vector3.Right : Vector3.Up;
            node.Basis = Basis.LookingAt(forward, up);
        }
    }
}
