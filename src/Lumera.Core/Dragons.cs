using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Les dragons et leurs cousins : silhouettes des grandes familles (fée-dragon aux ailes de papillon,
/// drake sans ailes, basilic hérissé, monstre des mers à voilure, grand dragon), redessinées en pavés.
/// </summary>
public static partial class Creatures
{
    /// <summary>Un modèle en cours d'assemblage : des pièces, et le pivot de chaque membre.</summary>
    private sealed class Sculpt
    {
        public readonly List<ModelPart> Parts = [];
        public readonly Dictionary<Limb, Vector3> Pivots = [];

        public void Box(Limb limb, float x, float y, float z, float w, float h, float d, int color,
            bool glow = false, float pitch = 0, float yaw = 0, float roll = 0) =>
            Parts.Add(new(limb, V(x, y, z), V(w, h, d), color, glow, V(pitch, yaw, roll)));

        /// <summary>Les deux pièces symétriques, à droite puis à gauche.</summary>
        public void Pair(Limb limb, float x, float y, float z, float w, float h, float d, int color,
            bool glow = false, float pitch = 0, float yaw = 0, float roll = 0)
        {
            Box(limb, x, y, z, w, h, d, color, glow, pitch, yaw, roll);
            Box(limb, -x, y, z, w, h, d, color, glow, pitch, -yaw, -roll);
        }

        public void Pivot(Limb limb, float x, float y, float z) => Pivots[limb] = V(x, y, z);

        /// <summary>Quatre pattes à cuisse, jarret, pied et trois griffes.</summary>
        public void Legs(float x, float front, float back, float hip, float thick, int skin, int dark, int claw, float splay = 0)
        {
            foreach (var (limb, side, z) in ((Limb, int, float)[])
                     [(Limb.LegFL, -1, front), (Limb.LegFR, 1, front), (Limb.LegBL, -1, back), (Limb.LegBR, 1, back)])
            {
                Pivot(limb, x * side, hip, z);
                Box(limb, x * side, hip * 0.72f, z + 0.02f, thick * 1.25f, hip * 0.55f, thick * 1.7f, skin, pitch: 0.2f, roll: splay * side);
                var foot = (x + splay * 0.25f) * side;
                Box(limb, foot, hip * 0.33f, z + 0.07f, thick * 0.85f, hip * 0.46f, thick, skin, pitch: -0.25f);
                Box(limb, foot, thick * 0.3f, z - thick * 0.35f, thick * 1.35f, thick * 0.6f, thick * 1.7f, dark);
                for (var c = -1; c <= 1; c++)
                    Box(limb, foot + c * thick * 0.45f, thick * 0.18f, z - thick * 1.35f, thick * 0.24f, thick * 0.3f, thick * 0.55f, claw);
            }
        }

        /// <summary>Agrandit tout le modèle.</summary>
        public void Scale(float by)
        {
            for (var i = 0; i < Parts.Count; i++)
                Parts[i] = Parts[i] with { Center = Parts[i].Center * by, Size = Parts[i].Size * by };
            foreach (var limb in Pivots.Keys.ToList()) Pivots[limb] *= by;
        }
    }

    private static CreatureModel FairyDragon()
    {
        const int Skin = 0xE8802E, Deep = 0xB4521E, Belly = 0xF8C45A, Night = 0x3D2A78, Edge = 0x22327A,
            Plum = 0x6A3FA8, Star = 0xF2F0FF, Turquoise = 0x38E8D0, Eye = 0x20143A;
        var s = new Sculpt();
        s.Pivot(Limb.Body, 0, 0.9f, 0);
        s.Box(Limb.Body, 0, 0.9f, 0.08f, 0.4f, 0.38f, 0.8f, Skin);
        s.Box(Limb.Body, 0, 0.96f, -0.36f, 0.36f, 0.42f, 0.34f, Skin, pitch: 0.3f);
        s.Box(Limb.Body, 0, 0.71f, 0.02f, 0.28f, 0.08f, 0.72f, Belly);
        for (var i = 0; i < 4; i++)
            s.Box(Limb.Body, 0, 1.15f, -0.28f + i * 0.2f, 0.05f, 0.16f, 0.1f, Turquoise, true, pitch: 0.6f);

        // Cou en col de cygne, petite tête, longues antennes.
        s.Pivot(Limb.Head, 0, 1.04f, -0.46f);
        s.Box(Limb.Head, 0, 1.14f, -0.6f, 0.2f, 0.38f, 0.22f, Skin, pitch: -0.55f);
        s.Box(Limb.Head, 0, 1.4f, -0.72f, 0.17f, 0.34f, 0.18f, Skin, pitch: -0.15f);
        s.Box(Limb.Head, 0, 1.62f, -0.82f, 0.3f, 0.26f, 0.34f, Skin);
        s.Box(Limb.Head, 0, 1.56f, -1.06f, 0.18f, 0.14f, 0.2f, Belly);
        s.Pair(Limb.Head, 0.155f, 1.67f, -0.9f, 0.02f, 0.1f, 0.1f, Eye);
        s.Pair(Limb.Head, 0.165f, 1.69f, -0.92f, 0.02f, 0.04f, 0.04f, Star, true);
        s.Pair(Limb.Head, 0.09f, 1.92f, -0.66f, 0.04f, 0.44f, 0.04f, Deep, pitch: 0.75f, roll: -0.25f);
        s.Pair(Limb.Head, 0.15f, 2.08f, -0.5f, 0.08f, 0.08f, 0.08f, Turquoise, true);
        s.Pair(Limb.Head, 0.2f, 1.66f, -0.7f, 0.14f, 0.18f, 0.04f, Plum, yaw: -0.6f);

        // La queue s'enroule au bout.
        s.Pivot(Limb.Tail, 0, 0.92f, 0.44f);
        (float Y, float Z, float Size)[] curl =
        [
            (0.9f, 0.62f, 0.24f), (0.8f, 0.9f, 0.19f), (0.76f, 1.17f, 0.15f), (0.82f, 1.4f, 0.13f),
            (0.98f, 1.54f, 0.12f), (1.17f, 1.52f, 0.1f), (1.28f, 1.38f, 0.09f), (1.24f, 1.22f, 0.08f),
        ];
        foreach (var (y, z, size) in curl)
            s.Box(Limb.Tail, 0, y, z, size, size, size + 0.14f, size > 0.11f ? Skin : Deep,
                pitch: y > 0.9f && z > 1.45f ? 1.2f : y > 1.2f ? 0.4f : 0);
        s.Box(Limb.Tail, 0, 1.13f, 1.14f, 0.04f, 0.16f, 0.12f, Turquoise, true);

        // Ailes de papillon couleur de nuit, semées d'étoiles.
        foreach (var (limb, side) in ((Limb, int)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            s.Pivot(limb, 0.2f * side, 1.14f, -0.1f);
            (float X, float Z, float W, float D, int Color)[] lobes =
            [
                (0.45f, -0.18f, 0.5f, 0.62f, Plum), (0.92f, -0.34f, 0.46f, 0.96f, Night), (1.36f, -0.52f, 0.42f, 0.86f, Night),
                (1.73f, -0.68f, 0.32f, 0.6f, Edge), (1.99f, -0.84f, 0.22f, 0.32f, Edge),
                (0.55f, 0.4f, 0.56f, 0.52f, Night), (1.02f, 0.5f, 0.38f, 0.42f, Edge), (1.3f, 0.66f, 0.2f, 0.2f, Edge),
            ];
            foreach (var (x, z, w, d, color) in lobes) s.Box(limb, x * side, 1.14f, z, w, 0.035f, d, color);
            // Dentelures du bord arrière, puis les nervures.
            foreach (var (x, z) in ((float, float)[])[(0.95f, 0.18f), (1.42f, -0.06f), (1.76f, -0.34f), (0.6f, 0.7f)])
                s.Box(limb, x * side, 1.14f, z, 0.14f, 0.03f, 0.14f, Edge, yaw: 0.8f * side);
            s.Box(limb, 1.0f * side, 1.16f, -0.62f, 1.7f, 0.05f, 0.06f, Skin, yaw: 0.34f * side);
            s.Box(limb, 0.8f * side, 1.16f, -0.12f, 1.1f, 0.045f, 0.04f, Deep, yaw: 0.12f * side);
            s.Box(limb, 0.72f * side, 1.16f, 0.32f, 0.9f, 0.045f, 0.04f, Deep, yaw: -0.4f * side);
            foreach (var (x, z, size) in ((float, float, float)[])
                     [(0.7f, -0.05f, 0.06f), (1.05f, -0.5f, 0.09f), (1.45f, -0.3f, 0.05f), (1.66f, -0.78f, 0.07f),
                      (0.85f, 0.45f, 0.08f), (1.15f, -0.08f, 0.045f), (1.9f, -0.86f, 0.045f), (0.5f, 0.56f, 0.045f)])
                s.Box(limb, x * side, 1.165f, z, size, 0.02f, size, Star, true, yaw: 0.78f);
        }
        s.Legs(0.19f, -0.28f, 0.34f, 0.74f, 0.1f, Skin, Deep, Belly);
        return new(Species.FeeDragon, "Fée-dragon",
            "Compagnon volant, très agile, aux ailes couleur de nuit. Aime les baies-lanternes.", 1.4f, 14f, s.Pivots, s.Parts);
    }

    private static CreatureModel Drake()
    {
        const int Hide = 0x7E6C44, Back = 0x52422A, Belly = 0xC9AE7A, Spine = 0x3A2E1C, Claw = 0xE9DFC4, Amber = 0xF2A446;
        var s = new Sculpt();
        s.Pivot(Limb.Body, 0, 0.86f, 0);
        s.Box(Limb.Body, 0, 0.84f, 0.08f, 0.6f, 0.46f, 1.15f, Hide);
        s.Box(Limb.Body, 0, 0.94f, -0.36f, 0.7f, 0.58f, 0.52f, Hide);
        s.Box(Limb.Body, 0, 0.58f, 0.02f, 0.46f, 0.1f, 1.05f, Belly);
        s.Box(Limb.Body, 0, 1.1f, 0.15f, 0.36f, 0.08f, 0.95f, Back);
        for (var i = 0; i < 7; i++)
        {
            var z = -0.54f + i * 0.19f;
            var y = z < -0.15f ? 1.32f : 1.22f;
            s.Box(Limb.Body, 0, y, z, 0.07f, 0.26f - i * 0.014f, 0.09f, Spine, pitch: 0.65f);
            s.Pair(Limb.Body, 0.2f, y - 0.14f, z + 0.08f, 0.06f, 0.12f, 0.07f, Back, pitch: 0.7f, roll: -0.35f);
        }

        // Long cou porté bas, cornes couchées en arrière.
        s.Pivot(Limb.Head, 0, 0.98f, -0.6f);
        s.Box(Limb.Head, 0, 1.03f, -0.76f, 0.38f, 0.38f, 0.34f, Hide, pitch: 0.35f);
        s.Box(Limb.Head, 0, 1.14f, -0.98f, 0.3f, 0.3f, 0.34f, Hide, pitch: 0.35f);
        s.Box(Limb.Head, 0, 1.23f, -1.24f, 0.42f, 0.3f, 0.38f, Hide);
        s.Box(Limb.Head, 0, 1.2f, -1.54f, 0.28f, 0.18f, 0.3f, Back);
        s.Box(Limb.Head, 0, 1.02f, -1.4f, 0.26f, 0.08f, 0.46f, Belly, pitch: -0.18f);
        s.Box(Limb.Head, 0, 1.33f, -1.66f, 0.1f, 0.1f, 0.08f, Spine, pitch: 0.4f);
        for (var i = 0; i < 3; i++) s.Pair(Limb.Head, 0.12f, 1.085f, -1.38f - i * 0.12f, 0.03f, 0.08f, 0.04f, Claw);
        s.Pair(Limb.Head, 0.215f, 1.3f, -1.32f, 0.02f, 0.07f, 0.11f, Amber, true);
        s.Pair(Limb.Head, 0.17f, 1.39f, -1.28f, 0.12f, 0.08f, 0.2f, Back);
        s.Pair(Limb.Head, 0.16f, 1.47f, -0.98f, 0.08f, 0.08f, 0.46f, Claw, pitch: -0.4f, yaw: 0.2f);
        s.Pair(Limb.Head, 0.25f, 1.16f, -1.08f, 0.06f, 0.06f, 0.24f, Spine, yaw: 0.55f);

        s.Pivot(Limb.Tail, 0, 0.86f, 0.62f);
        (float Y, float Z, float W, float L)[] tail =
            [(0.86f, 0.86f, 0.38f, 0.5f), (0.76f, 1.3f, 0.27f, 0.48f), (0.68f, 1.73f, 0.18f, 0.46f), (0.66f, 2.14f, 0.11f, 0.42f)];
        foreach (var (y, z, w, l) in tail)
        {
            s.Box(Limb.Tail, 0, y, z, w, w * 0.8f, l, Hide);
            s.Box(Limb.Tail, 0, y + w * 0.5f, z, 0.06f, w * 0.55f + 0.04f, 0.08f, Spine, pitch: 0.75f);
        }
        s.Box(Limb.Tail, 0, 0.66f, 2.4f, 0.05f, 0.24f, 0.2f, Amber, true, pitch: 0.6f);

        s.Legs(0.42f, -0.42f, 0.46f, 0.82f, 0.17f, Hide, Back, Claw, splay: 0.22f);
        return new(Species.Drake, "Drake des parois",
            "Compagnon sans ailes : grimpe les falaises et plane des hauteurs. Aime la galette de lune.", 1.3f, 10f, s.Pivots, s.Parts);
    }

    private static CreatureModel Basilisk()
    {
        const int Hide = 0x6F8294, Dark = 0x44566A, Belly = 0xAEB8C2, Spike = 0x2E3C50, Claw = 0xE8E2CF, Tooth = 0xF4F0E4,
            Eye = 0x6AD0FF;
        var s = new Sculpt();
        s.Pivot(Limb.Body, 0, 0.9f, 0);
        s.Box(Limb.Body, 0, 0.86f, 0.3f, 0.92f, 0.68f, 0.9f, Hide);
        s.Box(Limb.Body, 0, 1.02f, -0.38f, 1.14f, 0.86f, 0.76f, Hide);
        s.Box(Limb.Body, 0, 0.55f, 0.02f, 0.8f, 0.1f, 1.3f, Belly);
        s.Box(Limb.Body, 0, 1.46f, -0.38f, 0.8f, 0.1f, 0.6f, Dark);
        s.Box(Limb.Body, 0, 1.22f, 0.32f, 0.66f, 0.1f, 0.74f, Dark);
        // Une forêt de piques sur l'échine.
        for (var i = 0; i < 6; i++)
        {
            var z = -0.66f + i * 0.26f;
            var top = z < -0.05f ? 1.52f : 1.28f;
            var tall = 0.46f - Math.Abs(i - 1) * 0.04f;
            s.Box(Limb.Body, 0, top + tall * 0.4f, z, 0.1f, tall, 0.12f, Spike, pitch: 0.55f);
            s.Pair(Limb.Body, 0.28f, top + tall * 0.2f, z + 0.1f, 0.09f, tall * 0.7f, 0.1f, Spike, pitch: 0.6f, roll: -0.4f);
            s.Pair(Limb.Body, z < -0.05f ? 0.58f : 0.47f, top - 0.22f, z + 0.04f, 0.08f, tall * 0.55f, 0.08f, Dark, pitch: 0.6f, roll: -0.85f);
        }

        // Tête massive, gueule entrouverte.
        s.Pivot(Limb.Head, 0, 0.96f, -0.74f);
        s.Box(Limb.Head, 0, 0.98f, -1.08f, 0.72f, 0.48f, 0.58f, Hide);
        s.Box(Limb.Head, 0, 1.24f, -1.18f, 0.78f, 0.14f, 0.4f, Dark);
        s.Box(Limb.Head, 0, 0.9f, -1.48f, 0.54f, 0.3f, 0.28f, Hide);
        s.Box(Limb.Head, 0, 0.62f, -1.3f, 0.6f, 0.14f, 0.62f, Dark, pitch: -0.12f);
        for (var i = 0; i < 4; i++) s.Pair(Limb.Head, 0.25f, 0.73f, -1.12f - i * 0.14f, 0.05f, 0.1f, 0.06f, Tooth);
        s.Pair(Limb.Head, 0.09f, 0.72f, -1.59f, 0.06f, 0.12f, 0.05f, Tooth);
        s.Pair(Limb.Head, 0.365f, 1.11f, -1.3f, 0.02f, 0.09f, 0.14f, Eye, true);
        s.Pair(Limb.Head, 0.4f, 1.34f, -0.96f, 0.12f, 0.12f, 0.5f, Claw, pitch: -0.5f, yaw: 0.35f);
        s.Pair(Limb.Head, 0.4f, 0.82f, -0.96f, 0.08f, 0.08f, 0.34f, Spike, yaw: 0.6f);
        s.Box(Limb.Head, 0, 1.38f, -1.38f, 0.09f, 0.22f, 0.1f, Spike, pitch: 0.35f);
        s.Box(Limb.Head, 0, 1.42f, -1.08f, 0.09f, 0.3f, 0.1f, Spike, pitch: 0.55f);

        s.Pivot(Limb.Tail, 0, 0.82f, 0.74f);
        (float Y, float Z, float W, float L)[] tail = [(0.8f, 1.0f, 0.6f, 0.56f), (0.66f, 1.5f, 0.42f, 0.52f), (0.54f, 1.96f, 0.28f, 0.48f)];
        foreach (var (y, z, w, l) in tail)
        {
            s.Box(Limb.Tail, 0, y, z, w, w * 0.78f, l, Hide);
            s.Box(Limb.Tail, 0, y + w * 0.55f, z, 0.09f, w * 0.6f, 0.1f, Spike, pitch: 0.6f);
            s.Pair(Limb.Tail, w * 0.45f, y + w * 0.3f, z + 0.1f, 0.07f, w * 0.4f, 0.08f, Spike, pitch: 0.6f, roll: -0.6f);
        }
        s.Box(Limb.Tail, 0, 0.52f, 2.28f, 0.3f, 0.26f, 0.24f, Dark);
        s.Pair(Limb.Tail, 0.2f, 0.56f, 2.36f, 0.08f, 0.08f, 0.26f, Claw, yaw: 0.7f);

        s.Legs(0.6f, -0.46f, 0.48f, 0.8f, 0.27f, Hide, Dark, Claw, splay: 0.2f);
        return new(Species.Basilic, "Basilic",
            "Compagnon massif hérissé de piques : pétrifie les rôdeurs. Aime le ragoût des profondeurs.", 1f, 6f, s.Pivots, s.Parts);
    }

    private static CreatureModel Orca()
    {
        const int Hide = 0xB89060, Stripe = 0x6B4A2C, Belly = 0xE8D6AC, Sail = 0xC9703A, Bone = 0x50341E, Tooth = 0xF6F0DE,
            Eye = 0x38E8D0;
        var s = new Sculpt();
        s.Pivot(Limb.Body, 0, 0.7f, 0);
        s.Box(Limb.Body, 0, 0.7f, -0.05f, 0.62f, 0.62f, 1.3f, Hide);
        s.Box(Limb.Body, 0, 0.72f, -0.8f, 0.52f, 0.52f, 0.34f, Hide);
        s.Box(Limb.Body, 0, 0.4f, -0.15f, 0.5f, 0.1f, 1.3f, Belly);
        for (var i = 0; i < 4; i++) s.Box(Limb.Body, 0, 0.78f, -0.55f + i * 0.33f, 0.66f, 0.5f, 0.09f, Stripe);
        // La grande voilure à épines.
        for (var i = 0; i < 6; i++)
        {
            var z = -0.72f + i * 0.26f;
            var tall = 0.62f - Math.Abs(i - 2) * 0.07f;
            s.Box(Limb.Body, 0, 0.98f + tall * 0.45f, z + tall * 0.2f, 0.06f, tall, 0.06f, Bone, pitch: 0.5f);
            s.Box(Limb.Body, 0, 0.98f + tall * 0.25f, z + tall * 0.25f, 0.03f, tall * 0.55f, 0.24f, Sail);
        }

        // Long museau plein de dents.
        s.Pivot(Limb.Head, 0, 0.7f, -0.92f);
        s.Box(Limb.Head, 0, 0.74f, -1.14f, 0.46f, 0.42f, 0.44f, Hide);
        s.Box(Limb.Head, 0, 0.77f, -1.68f, 0.24f, 0.17f, 0.72f, Hide);
        s.Box(Limb.Head, 0, 0.87f, -1.6f, 0.1f, 0.06f, 0.6f, Stripe);
        s.Box(Limb.Head, 0, 0.52f, -1.56f, 0.22f, 0.09f, 0.78f, Belly, pitch: -0.13f);
        for (var i = 0; i < 6; i++) s.Pair(Limb.Head, 0.1f, 0.65f, -1.4f - i * 0.11f, 0.035f, 0.1f, 0.035f, Tooth);
        s.Pair(Limb.Head, 0.235f, 0.82f, -1.24f, 0.02f, 0.09f, 0.11f, Eye, true);
        s.Pair(Limb.Head, 0.2f, 0.98f, -1.0f, 0.07f, 0.07f, 0.4f, Bone, pitch: -0.45f, yaw: 0.3f);
        s.Pair(Limb.Head, 0.27f, 0.62f, -0.98f, 0.04f, 0.26f, 0.2f, Sail, roll: -0.5f, pitch: 0.5f);

        s.Pivot(Limb.Tail, 0, 0.7f, 0.55f);
        (float Z, float W, float L)[] tail = [(0.86f, 0.46f, 0.56f), (1.34f, 0.32f, 0.5f), (1.76f, 0.2f, 0.44f), (2.1f, 0.12f, 0.34f)];
        foreach (var (z, w, l) in tail)
        {
            s.Box(Limb.Tail, 0, 0.7f, z, w, w, l, Hide);
            s.Box(Limb.Tail, 0, 0.7f + w * 0.1f, z, w + 0.03f, w * 0.7f, 0.07f, Stripe);
            s.Box(Limb.Tail, 0, 0.7f + w * 0.6f, z, 0.04f, w * 0.6f + 0.04f, 0.06f, Bone, pitch: 0.6f);
        }
        s.Box(Limb.Tail, 0, 0.93f, 2.38f, 0.04f, 0.52f, 0.2f, Sail, pitch: 0.75f);
        s.Box(Limb.Tail, 0, 0.49f, 2.36f, 0.04f, 0.42f, 0.18f, Sail, pitch: -0.75f);

        foreach (var (limb, side) in ((Limb, int)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            s.Pivot(limb, 0.3f * side, 0.52f, -0.5f);
            s.Box(limb, 0.55f * side, 0.5f, -0.44f, 0.5f, 0.04f, 0.34f, Sail, yaw: -0.35f * side);
            s.Box(limb, 0.82f * side, 0.5f, -0.3f, 0.26f, 0.035f, 0.2f, Sail, yaw: -0.5f * side);
            s.Box(limb, 0.6f * side, 0.52f, -0.62f, 0.62f, 0.06f, 0.07f, Bone, yaw: -0.4f * side);
        }
        return new(Species.Orque, "Orque des mers",
            "Monstre marin à voilure, doux avec qui l'apprivoise : nage vite et partage son air. Aime le nectar.",
            1.6f, 11f, s.Pivots, s.Parts);
    }

    private static CreatureModel GreatDragon()
    {
        const int Red = 0xB02230, Dark = 0x6E101C, Skin = 0x8C1826, Vein = 0xC83A3E, Belly = 0xDC8C58, Horn = 0x2C1C22,
            Claw = 0xEADCC0, Fire = 0xFFB648;
        var s = new Sculpt();
        s.Pivot(Limb.Body, 0, 1.1f, 0);
        s.Box(Limb.Body, 0, 1.08f, 0.14f, 0.64f, 0.58f, 1.05f, Red);
        s.Box(Limb.Body, 0, 1.22f, -0.42f, 0.74f, 0.72f, 0.52f, Red);
        for (var i = 0; i < 6; i++) s.Box(Limb.Body, 0, 0.82f + (i < 2 ? 0.05f : 0), -0.52f + i * 0.21f, 0.46f, 0.1f, 0.17f, Belly);
        s.Box(Limb.Body, 0, 1.04f, -0.69f, 0.3f, 0.24f, 0.04f, Fire, true);
        for (var i = 0; i < 6; i++)
            s.Box(Limb.Body, 0, (i < 2 ? 1.68f : 1.46f), -0.5f + i * 0.22f, 0.07f, 0.26f, 0.1f, Horn, pitch: 0.65f);

        // Cou en S et tête couronnée.
        s.Pivot(Limb.Head, 0, 1.38f, -0.6f);
        s.Box(Limb.Head, 0, 1.56f, -0.74f, 0.36f, 0.48f, 0.34f, Red, pitch: -0.6f);
        s.Box(Limb.Head, 0, 1.9f, -0.9f, 0.28f, 0.44f, 0.28f, Red, pitch: -0.25f);
        s.Box(Limb.Head, 0, 2.18f, -0.93f, 0.26f, 0.3f, 0.26f, Red, pitch: 0.2f);
        foreach (var (y, z) in ((float, float)[])[(1.66f, -0.6f), (1.98f, -0.74f), (2.3f, -0.78f)])
            s.Box(Limb.Head, 0, y, z, 0.06f, 0.2f, 0.07f, Horn, pitch: 0.9f);
        s.Box(Limb.Head, 0, 2.3f, -1.14f, 0.38f, 0.3f, 0.44f, Red);
        s.Box(Limb.Head, 0, 2.27f, -1.5f, 0.26f, 0.18f, 0.32f, Skin);
        s.Box(Limb.Head, 0, 2.06f, -1.37f, 0.24f, 0.08f, 0.5f, Dark, pitch: -0.25f);
        for (var i = 0; i < 3; i++) s.Pair(Limb.Head, 0.11f, 2.14f, -1.34f - i * 0.12f, 0.03f, 0.09f, 0.035f, Claw);
        s.Pair(Limb.Head, 0.195f, 2.36f, -1.22f, 0.02f, 0.07f, 0.11f, Fire, true);
        s.Pair(Limb.Head, 0.17f, 2.56f, -0.86f, 0.08f, 0.08f, 0.62f, Horn, pitch: -0.45f, yaw: 0.2f);
        s.Pair(Limb.Head, 0.25f, 2.3f, -0.9f, 0.06f, 0.06f, 0.34f, Horn, yaw: 0.45f);

        s.Pivot(Limb.Tail, 0, 1.06f, 0.62f);
        (float Y, float Z, float W)[] tail =
            [(1.02f, 0.86f, 0.42f), (0.86f, 1.28f, 0.32f), (0.7f, 1.68f, 0.24f), (0.62f, 2.08f, 0.17f), (0.66f, 2.46f, 0.12f), (0.82f, 2.76f, 0.09f)];
        foreach (var (y, z, w) in tail)
        {
            s.Box(Limb.Tail, 0, y, z, w, w * 0.9f, 0.62f, Red, pitch: z < 2 ? -0.3f : z > 2.3f ? 0.4f : 0);
            s.Box(Limb.Tail, 0, y + w * 0.6f, z, 0.05f, w * 0.5f + 0.05f, 0.08f, Horn, pitch: 0.7f);
        }
        // Des raccords entre les tronçons, pour que la queue reste d'un seul tenant.
        foreach (var (a, b) in tail.Zip(tail.Skip(1)))
            s.Box(Limb.Tail, 0, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2, b.W * 0.95f, b.W * 0.9f + Math.Abs(b.Y - a.Y) * 0.6f, 0.3f, Red);
        s.Box(Limb.Tail, 0, 0.98f, 2.98f, 0.34f, 0.05f, 0.34f, Dark, yaw: 0.785f, pitch: 0.4f);

        // Vastes ailes à doigts.
        foreach (var (limb, side) in ((Limb, int)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            s.Pivot(limb, 0.3f * side, 1.46f, -0.2f);
            (float X, float Front, float Back)[] panels =
                [(0.62f, -0.3f, 0.82f), (1.06f, -0.38f, 1.02f), (1.5f, -0.46f, 0.78f), (1.94f, -0.5f, 0.9f), (2.36f, -0.46f, 0.42f), (2.72f, -0.4f, 0.52f), (3.02f, -0.34f, 0)];
            foreach (var (x, front, back) in panels)
                s.Box(limb, x * side, 1.46f, (front + back) / 2, x > 2.9f ? 0.2f : 0.45f, 0.035f, back - front, Skin);
            s.Box(limb, 0.95f * side, 1.5f, -0.36f, 1.3f, 0.11f, 0.11f, Red, yaw: 0.12f * side);
            s.Box(limb, 2.3f * side, 1.5f, -0.45f, 1.5f, 0.08f, 0.08f, Red, yaw: -0.1f * side);
            s.Box(limb, 1.62f * side, 1.62f, -0.6f, 0.08f, 0.22f, 0.08f, Claw, pitch: -0.5f);
            foreach (var (x, back) in ((float, float)[])[(1.1f, 1.0f), (1.95f, 0.88f), (2.72f, 0.5f)])
                s.Box(limb, x * side, 1.49f, (back - 0.4f) / 2, 0.055f, 0.05f, back + 0.4f, Vein);
        }
        s.Legs(0.42f, -0.4f, 0.5f, 0.96f, 0.19f, Red, Dark, Claw, splay: 0.15f);
        s.Scale(2.2f);
        return new(Species.Dragon, "Dragon carmin",
            "Créature légendaire des Pics de Brume. Posé, il accepte un ragoût et laisse une écaille.", 3f, 12f, s.Pivots, s.Parts);
    }
}
