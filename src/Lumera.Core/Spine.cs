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

    /// <summary>
    /// Quatre pattes à trois articulations (haut, bas, pied) placées selon les appuis de la bête,
    /// avec leurs griffes. topX : écart des épaules ; x : écart des pieds.
    /// </summary>
    public static void Legs(this Model m, Creatures.Rig rig, float topX, float x, float fat, Pelt pelt, int claw, int clawTip, bool hoof = false)
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        foreach (var side in (float[])[-1, 1])
        for (var pair = 0; pair < 2; pair++)
        {
            var (top, knee, ankle) = pair == 0 ? (rig.Shoulder, rig.Elbow, rig.Wrist) : (rig.Hip, rig.Knee, rig.Ankle);
            var first = (pair == 0 ? Limb.LegFL : Limb.LegBL) + (side < 0 ? 0 : 1);
            Limb upper = first, lower = first - Limb.LegFL + Limb.KneeFL, paw = first - Limb.LegFL + Limb.PawFL;
            var at = side * x;
            Vector3 At(Vector2 v) => P(at, v.Y, v.X);
            m.Pivots[upper] = P(side * topX, top.Y, top.X);
            m.Pivots[lower] = At(knee);
            m.Pivots[paw] = At(ankle);
            var size = fat * (pair == 0 ? 1f : 1.12f);
            m.Beam(upper, P(side * (topX + 0.01f), top.Y + 0.06f, top.X), At(Vector2.Lerp(top, knee, 1.08f)), 0.16f * size, 0.21f * size, pelt.Limbs(pair + 1));
            m.Beam(lower, At(Vector2.Lerp(knee, ankle, -0.1f)), At(Vector2.Lerp(knee, ankle, 1.06f)), 0.11f * size, 0.125f * size, pelt.Limbs(pair + 3));
            var heel = ankle.X - 0.04f;
            m.Beam(paw, At(ankle + new Vector2(0, 0.03f)), P(at, 0.07f, heel - 0.05f), 0.092f * fat, 0.092f * fat, Pelt.Solid(pelt.Dark, pelt.Night, 3));
            if (hoof)
            {
                // Un sabot fendu, cerclé de sa marque lumineuse.
                m.Box(paw, P(at, 0.045f, heel - 0.07f), P(0.1f, 0.09f, 0.13f), px => px.Face == Face.Near && px.X == px.Columns / 2 ? pelt.Night : claw);
                m.Box(paw, P(at, 0.108f, heel - 0.055f), P(0.11f, 0.035f, 0.12f), _ => new Paint(pelt.Spot, true));
                continue;
            }
            m.Box(paw, P(at, 0.05f * fat, heel - 0.08f), P(0.17f * fat, 0.1f * fat, 0.18f * fat), Pelt.Solid(pelt.Night, pelt.Night, 4));
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(paw, P(at + toe * 0.058f * fat, 0.06f * fat, heel - 0.15f * fat), P(at + toe * 0.075f * fat, 0.014f * fat, heel - 0.28f * fat),
                    0.042f * fat, 0.042f * fat, Pelt.Solid(claw, clawTip));
        }
    }
}
