using System.Numerics;

namespace Lumera.Core;

/// <summary>Le cou et la queue articulés des dragons : des volumes en chaîne.</summary>
internal static class Spine
{
    public static readonly Limb[] NeckJoints = [Limb.Head, Limb.Neck2, Limb.Neck3];

    /// <summary>Trois tronçons de cou ; le crâne pivote au dernier point.</summary>
    public static void Neck(this Model m, Vector3[] points, float[] girth, Pelt pelt)
    {
        for (var i = 0; i < 3; i++)
        {
            var d = Vector3.Normalize(points[i + 1] - points[i]);
            m.Pivots[NeckJoints[i]] = points[i];
            m.Beam(NeckJoints[i], points[i] - d * 0.045f, points[i + 1] + d * 0.045f, girth[i], girth[i] * 1.1f, pelt.Hide(4 + i, i < 2));
        }
        m.Pivots[Limb.Skull] = points[3];
    }

    /// <summary>Les trois premiers tronçons de la queue vont ensemble ; chacun des suivants a son articulation.</summary>
    public static Limb TailJoint(int i) => i < 3 ? Limb.Tail : Limb.Tail2 + (i - 3);

    public static void Tail(this Model m, Vector3[] points, float[] thick, Pelt pelt)
    {
        for (var i = 0; i < thick.Length; i++)
        {
            var d = Vector3.Normalize(points[i + 1] - points[i]);
            if (i == 0 || i >= 3) m.Pivots[TailJoint(i)] = points[i];
            m.Beam(TailJoint(i), points[i] - d * thick[i] * 0.3f, points[i + 1] + d * thick[i] * 0.3f, thick[i], thick[i], pelt.Hide(9 + i));
        }
    }
}
