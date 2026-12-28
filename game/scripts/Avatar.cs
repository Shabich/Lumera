using Godot;

namespace Lumera.Game;

/// <summary>Silhouette d'un autre veilleur : une cape sombre, une tête, des marques lumineuses.</summary>
public static class Avatar
{
    public static Node3D Build(int id, string name)
    {
        // Une couleur du réseau de Lumera par joueur.
        Color[] threads = [new("38e8d0"), new("9b6cff"), new("4aa8ff")];
        var thread = threads[id % threads.Length];
        var cloak = new Color("2b2f55");

        var root = new Node3D();
        void Box(Vector3 size, Vector3 at, Color color) => root.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh
            {
                Size = size,
                Material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    AlbedoColor = color,
                },
            },
            Position = at,
        });

        Box(new(0.22f, 0.7f, 0.22f), new(-0.13f, 0.35f, 0), cloak.Darkened(0.3f)); // jambes
        Box(new(0.22f, 0.7f, 0.22f), new(0.13f, 0.35f, 0), cloak.Darkened(0.3f));
        Box(new(0.55f, 0.65f, 0.3f), new(0, 1.02f, 0), cloak); // corps
        Box(new(0.14f, 0.65f, 0.2f), new(-0.36f, 1.02f, 0), cloak.Lightened(0.1f)); // bras
        Box(new(0.14f, 0.65f, 0.2f), new(0.36f, 1.02f, 0), cloak.Lightened(0.1f));
        Box(new(0.15f, 0.08f, 0.22f), new(-0.36f, 0.85f, 0), thread); // marques
        Box(new(0.15f, 0.08f, 0.22f), new(0.36f, 0.85f, 0), thread);
        Box(new(0.45f, 0.45f, 0.45f), new(0, 1.58f, 0), new Color("e8c9a8")); // tête
        Box(new(0.09f, 0.06f, 0.02f), new(-0.1f, 1.6f, -0.23f), thread); // yeux
        Box(new(0.09f, 0.06f, 0.02f), new(0.1f, 1.6f, -0.23f), thread);

        root.AddChild(new Label3D
        {
            Text = name,
            Position = new Vector3(0, 2.15f, 0),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 48,
            PixelSize = 0.005f,
            Modulate = thread,
        });
        return root;
    }
}
