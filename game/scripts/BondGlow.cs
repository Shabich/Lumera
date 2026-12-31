using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les motifs du lien à l'écran : un seul matériau pour le joueur et sa monture.</summary>
internal static class BondGlow
{
    public static readonly ShaderMaterial Material = new() { Shader = GD.Load<Shader>("res://shaders/motifs.gdshader") };

    public static void Light(int level, float day, double sinceBond)
    {
        Material.SetShaderParameter("eclat", BondMarks.Opacity(level, day, sinceBond));
        Material.SetShaderParameter("eclair", BondMarks.Flash(sinceBond));
    }

    /// <summary>Une seule forme à partir de carrés (quatre coins et une couleur) ; null s'il n'y en a aucun.</summary>
    public static ArrayMesh? Mesh(IReadOnlyList<(Vector3 A, Vector3 B, Vector3 C, Vector3 D, int Color)> quads)
    {
        if (quads.Count == 0) return null;
        var vertices = new Vector3[quads.Count * 4];
        var colors = new Color[quads.Count * 4];
        var indices = new int[quads.Count * 6];
        for (var i = 0; i < quads.Count; i++)
        {
            var q = quads[i];
            var v = i * 4;
            (vertices[v], vertices[v + 1], vertices[v + 2], vertices[v + 3]) = (q.A, q.B, q.C, q.D);
            var color = new Color(((q.Color >> 16) & 255) / 255f, ((q.Color >> 8) & 255) / 255f, (q.Color & 255) / 255f);
            for (var k = 0; k < 4; k++) colors[v + k] = color;
            (indices[i * 6], indices[i * 6 + 1], indices[i * 6 + 2]) = (v, v + 1, v + 2);
            (indices[i * 6 + 3], indices[i * 6 + 4], indices[i * 6 + 5]) = (v, v + 2, v + 3);
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Godot.Mesh.ArrayType.Color] = colors;
        arrays[(int)Godot.Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, Material);
        return mesh;
    }
}
