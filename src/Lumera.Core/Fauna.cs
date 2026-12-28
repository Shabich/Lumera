using System.Numerics;

namespace Lumera.Core;

/// <summary>Les animaux : des volumes droits, des pelages peints pixel par pixel, des détails lumineux.</summary>
public static partial class Creatures
{
    private static Limb[] FourLegs => [Limb.LegFL, Limb.LegFR, Limb.LegBL, Limb.LegBR];

    /// <summary>La patte, son côté (-1 ou 1) et si elle est à l'avant.</summary>
    private static (Limb Limb, float Side, bool Front) Foot(Limb limb) =>
        (limb, limb is Limb.LegFL or Limb.LegBL ? -1 : 1, limb is Limb.LegFL or Limb.LegFR);

    private static Vector3 At(float x, float y, float z) => new(x, y, z);

    private static CreatureModel Deer()
    {
        const int Coat = 0x6E5A7A, Dark = 0x4A3B55, Light = 0x8A7496, Belly = 0xD6C6D6, Hoof = 0x2A2036,
            Turquoise = 0x38E8D0, Pale = 0xC8FFF4, Violet = 0x9B6CFF, Ink = 0x1A1430;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Belly, 21);
        var legs = new Pelt(Coat, Light, Dark, Hoof, Belly, Belly, Dark, Violet, Turquoise, Turquoise);
        static Func<Pixel, Paint> Glow(int color) => _ => new Paint(color, true);

        // Le flanc porte des lunules turquoise, et le dos une raie sombre.
        Func<Pixel, Paint> Spotted(int salt) => px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                var row = (int)(px.Rows * 0.68f);
                if ((px.Y == row || px.Y == row - 1) && (px.X + salt) % 4 == 1) return new(Turquoise, true);
                if (px.Y == row - 3 && (px.X + salt) % 5 == 3) return new(Pale, true);
            }
            if (px.Face == Face.Top && Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1) return Dark;
            return fur(px);
        };
        m.Pivots[Limb.Body] = At(0, 0.95f, 0);
        m.Beam(Limb.Body, At(0, 1.0f, -0.48f), At(0, 0.95f, -0.06f), 0.44f, 0.46f, Spotted(0));
        m.Beam(Limb.Body, At(0, 0.945f, -0.1f), At(0, 0.945f, 0.24f), 0.36f, 0.38f, Spotted(2));
        m.Beam(Limb.Body, At(0, 0.955f, 0.2f), At(0, 0.99f, 0.5f), 0.4f, 0.42f, Spotted(4));
        foreach (var side in (float[])[-1, 0, 1])
            m.Tuft(Limb.Body, At(side * 0.09f, 1.05f - MathF.Abs(side) * 0.04f, -0.46f), At(side * 0.16f, 0.66f, -0.62f), Vector3.UnitX, 0.2f, Light, Belly);

        m.Pivots[Limb.Head] = At(0, 1.1f, -0.4f);
        m.Beam(Limb.Head, At(0, 1.06f, -0.36f), At(0, 1.56f, -0.56f), 0.17f, 0.2f, fur);
        for (var i = 0; i < 4; i++)
            m.Tuft(Limb.Head, At(0, 1.5f - i * 0.12f, -0.45f + i * 0.04f), At(0, 1.46f - i * 0.13f, -0.24f + i * 0.04f), Vector3.UnitY, 0.13f, Dark, Violet);
        m.Beam(Limb.Head, At(0, 1.63f, -0.47f), At(0, 1.6f, -0.74f), 0.27f, 0.23f,
            px => Craft.Eye(px, 4, 3, Turquoise, Ink) ?? fur(px));
        m.Beam(Limb.Head, At(0, 1.575f, -0.72f), At(0, 1.55f, -0.91f), 0.16f, 0.13f, px =>
            px.Face == Face.Far ? px.Y >= px.Rows - 2 ? Ink : Belly : px.Face == Face.Top && px.X >= px.Columns - 2 ? Ink : Craft.Fur(Light, Belly, Coat, Belly, 22, 0.5f)(px));
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.11f, 1.66f, -0.52f), At(side * 0.4f, 1.8f, -0.42f), At(0, 1, 0), 0.17f,
                (t, s, edge) => edge < 0.025f ? Dark : MathF.Abs(s) < 0.03f && t < 0.75f ? Violet : Coat);
            // Les bois : deux perches ramifiées qui éclairent.
            Vector3[] beam = [At(side * 0.06f, 1.72f, -0.56f), At(side * 0.17f, 1.96f, -0.5f), At(side * 0.33f, 2.1f, -0.42f), At(side * 0.36f, 2.34f, -0.48f)];
            for (var i = 0; i < 3; i++) m.Beam(Limb.Head, beam[i], beam[i + 1], 0.065f - i * 0.014f, 0.065f - i * 0.014f, Glow(Turquoise));
            foreach (var (from, tip) in ((Vector3, Vector3)[])
                     [(beam[1], At(side * 0.1f, 2.16f, -0.68f)), (beam[2], At(side * 0.55f, 2.2f, -0.4f)), (beam[2], At(side * 0.26f, 2.3f, -0.28f)), (beam[3], At(side * 0.28f, 2.48f, -0.56f))])
            {
                m.Beam(Limb.Head, from, tip, 0.034f, 0.034f, Glow(Turquoise));
                m.Box(Limb.Head, tip, At(0.062f, 0.062f, 0.062f), Glow(Pale));
            }
        }

        m.Pivots[Limb.Tail] = At(0, 1.05f, 0.46f);
        m.Beam(Limb.Tail, At(0, 1.04f, 0.46f), At(0, 1.16f, 0.62f), 0.12f, 0.1f, fur);
        foreach (var (x, y) in ((float, float)[])[(0, 1.36f), (-0.13f, 1.26f), (0.13f, 1.26f)])
            m.Tuft(Limb.Tail, At(0, 1.13f, 0.58f), At(x, y, 0.8f), Vector3.UnitX, 0.13f, Violet, Belly, true);

        m.Legs(DeerRig, 0.15f, 0.16f, 0.66f, legs, Hoof, Hoof, true);
        return new(Species.CerfLanterne, "Cerf-lanterne",
            "Paisible et craintif. Approche-le en marchant. Ses bois éclairent les clairières.", 1.1f, 6.5f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Pelotin()
    {
        const int Down = 0xEDE3F2, Shade = 0xCBBBDD, White = 0xFCF8FF, Feet = 0x6E5A7A, Blue = 0x4AA8FF, Sky = 0xA8DCFF,
            Cheek = 0xF4B4C8, Nose = 0xD8A8B8;
        var m = new Model();
        var fur = Craft.Fur(Down, White, Shade, White, 23);

        // Une boule de duvet : un pavé, et deux autres qui l'arrondissent.
        m.Pivots[Limb.Body] = At(0, 0.42f, 0);
        m.Box(Limb.Body, At(0, 0.46f, 0.04f), At(0.56f, 0.5f, 0.56f), fur);
        m.Box(Limb.Body, At(0, 0.46f, 0.04f), At(0.66f, 0.38f, 0.46f), fur);
        m.Box(Limb.Body, At(0, 0.47f, 0.04f), At(0.44f, 0.6f, 0.44f), fur);
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 4; i++)
                m.Tuft(Limb.Body, At(side * 0.32f, 0.56f - i % 2 * 0.14f, -0.14f + i * 0.12f), At(side * 0.46f, 0.52f - i % 2 * 0.16f, -0.06f + i * 0.13f), Vector3.UnitY, 0.14f, Down, White);
        for (var i = -1; i <= 1; i++)
            m.Tuft(Limb.Body, At(i * 0.1f, 0.75f, 0.02f + MathF.Abs(i) * 0.06f), At(i * 0.19f, 0.92f, 0.16f), Vector3.UnitX, 0.12f, Down, White);

        m.Pivots[Limb.Head] = At(0, 0.44f, -0.28f);
        m.Box(Limb.Head, At(0, 0.48f, -0.34f), At(0.4f, 0.36f, 0.26f), px =>
        {
            if (px.Face == Face.Near)
            {
                // Le visage : un regard fin et lumineux, des joues roses.
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                if (Craft.Gaze(px, 1, 5, 0x9B6CFF, 0x4A3B55) is { } eye) return eye;
                if (x is >= 0 and <= 2 && px.Y is 2 or 3) return Cheek;
                if (x == 6 && px.Y is 3 or 4) return Nose;
            }
            return fur(px);
        });
        foreach (var side in (float[])[-1, 1])
        {
            // Antennes à houppe lumineuse.
            Vector3 a = At(side * 0.08f, 0.64f, -0.36f), b = At(side * 0.12f, 0.82f, -0.43f), c = At(side * 0.19f, 0.93f, -0.4f);
            m.Beam(Limb.Head, a, b, 0.034f, 0.034f, _ => Feet);
            m.Beam(Limb.Head, b, c, 0.03f, 0.03f, _ => Feet);
            m.Box(Limb.Head, c, At(0.1f, 0.1f, 0.1f), px => new Paint(px.Face == Face.Top ? Sky : Blue, true));
            foreach (var (x, y) in ((float, float)[])[(0.12f, 0), (-0.12f, 0), (0, 0.12f), (0, -0.12f)])
                m.Flap(Limb.Head, c, c + At(x, y, 0.02f), At(-y, x, 0), 0.07f, (_, _, _) => new(Sky, true));
        }

        m.Pivots[Limb.Tail] = At(0, 0.48f, 0.33f);
        m.Box(Limb.Tail, At(0, 0.54f, 0.4f), At(0.18f, 0.18f, 0.18f), Craft.Fur(Shade, Down, Feet, Down, 24));
        foreach (var (x, y) in ((float, float)[])[(0, 0.78f), (-0.14f, 0.66f), (0.14f, 0.66f)])
            m.Tuft(Limb.Tail, At(0, 0.56f, 0.44f), At(x, y, 0.62f), Vector3.UnitX, 0.14f, Shade, White);

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.19f, z = front ? -0.18f : 0.2f;
            m.Pivots[limb] = At(x, 0.27f, z);
            m.Box(limb, At(x, 0.18f, z), At(0.1f, 0.2f, 0.1f), Pelt.Solid(Feet, 0x4A3B55, 5));
            m.Box(limb, At(x, 0.04f, z - 0.03f), At(0.13f, 0.08f, 0.17f), px => px.Face == Face.Near && px.X % 2 == 0 ? 0x4A3B55 : Nose);
        }
        return new(Species.Pelotin, "Pelotin", "Boule de duvet curieuse. Vient vers qui tient du blé-lune.", 0.9f, 3.5f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Swinger()
    {
        const int Coat = 0x4C5AA8, Dark = 0x2F3670, Light = 0x6A7AC8, Face_ = 0xE4D4F0, Ink = 0x141830, Turquoise = 0x38E8D0,
            Violet = 0x9B6CFF, Hand = 0xC9A8D8, Pale = 0xC8FFF4;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Face_, 25);

        m.Pivots[Limb.Body] = At(0, 0.55f, 0);
        m.Beam(Limb.Body, At(0, 0.63f, -0.22f), At(0, 0.56f, 0.04f), 0.32f, 0.32f, fur);
        m.Beam(Limb.Body, At(0, 0.55f, 0), At(0, 0.52f, 0.3f), 0.26f, 0.26f, fur);
        for (var i = 0; i < 5; i++)
        {
            var z = -0.16f + i * 0.1f;
            var y = 0.78f - i * 0.028f;
            m.Flap(Limb.Body, At(0, y - 0.04f, z), At(0, y + 0.14f - i * 0.01f, z + 0.1f), Vector3.UnitZ, 0.09f, (_, _, _) => new(Violet, true));
        }

        m.Pivots[Limb.Head] = At(0, 0.7f, -0.2f);
        m.Box(Limb.Head, At(0, 0.85f, -0.29f), At(0.4f, 0.34f, 0.28f), px =>
        {
            if (px.Face != Face.Near) return fur(px);
            // Un masque clair en cœur, un regard effilé.
            var x = Math.Min(px.X, px.Columns - 1 - px.X);
            if (Craft.Gaze(px, 2, 5, Turquoise, Ink) is { } eye) return eye;
            if (x == 0 || px.Y >= px.Rows - 2 || (px.Y >= px.Rows - 4 && x >= px.Columns / 2 - 1)) return fur(px);
            return Face_;
        });
        m.Box(Limb.Head, At(0, 0.765f, -0.45f), At(0.16f, 0.11f, 0.07f), px => px.Face == Face.Near && px.Y >= px.Rows - 2 && px.X is 2 or 3 ? Ink : Face_);
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Head, At(side * 0.19f, 0.9f, -0.26f), At(side * 0.5f, 1.12f, -0.2f), At(-side * 0.6f, 0.8f, 0), 0.24f,
                (t, s, edge) => edge < 0.035f ? Dark : t < 0.7f && MathF.Abs(s) < 0.055f ? Violet : Coat);
        foreach (var (x, y) in ((float, float)[])[(0, 1.2f), (-0.11f, 1.13f), (0.11f, 1.13f)])
            m.Tuft(Limb.Head, At(x * 0.4f, 1.0f, -0.26f), At(x, y, -0.16f), Vector3.UnitX, 0.1f, Light, Violet);

        // La longue queue remonte en crosse et finit en lanterne.
        m.Pivots[Limb.Tail] = At(0, 0.56f, 0.24f);
        Vector3[] tail = [At(0, 0.54f, 0.24f), At(0, 0.56f, 0.5f), At(0, 0.72f, 0.66f), At(0, 0.95f, 0.68f), At(0, 1.14f, 0.56f), At(0, 1.18f, 0.4f)];
        for (var i = 0; i < 5; i++)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var thick = 0.11f - i * 0.012f;
            m.Beam(Limb.Tail, tail[i] - d * 0.02f, tail[i + 1] + d * 0.02f, thick, thick, px => px.X % 4 == 3 ? Violet : Pelt.Grain(px.X, px.Y, 26, 4) == 0 ? Coat : Dark);
        }
        m.Box(Limb.Tail, At(0, 1.09f, 0.37f), At(0.17f, 0.19f, 0.17f), px => new Paint(px.X == px.Columns / 2 || px.Y == px.Rows / 2 ? Pale : Turquoise, true));
        foreach (var (x, z) in ((float, float)[])[(0.14f, 0), (-0.14f, 0), (0, 0.14f), (0, -0.14f)])
            m.Flap(Limb.Tail, At(0, 1.21f, 0.38f), At(x, 1.06f, 0.37f + z), At(-z, 0, x), 0.12f, (t, _, edge) => edge < 0.022f ? Violet : Dark);

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.19f, z = front ? -0.17f : 0.19f, bend = front ? 0.06f : -0.06f;
            var paint = Craft.Fur(front ? Coat : Dark, Light, Dark, Coat, 27);
            m.Pivots[limb] = At(side * 0.11f, 0.5f, z);
            m.Beam(limb, At(side * 0.11f, 0.52f, z), At(x * 1.12f, 0.29f, z + bend), 0.11f, 0.11f, paint);
            m.Beam(limb, At(x * 1.12f, 0.31f, z + bend), At(x * 1.1f, 0.06f, z), 0.075f, 0.075f, paint);
            m.Box(limb, At(x * 1.1f, 0.035f, z - 0.035f), At(0.1f, 0.07f, 0.16f), px => px.Face == Face.Near && px.X == 1 ? Face_ : Hand);
        }
        return new(Species.Balancin, "Balancin", "Acrobate de la jungle. Offre-lui une baie : il te rapporte du nectar.", 1.2f, 5f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Digger()
    {
        const int Shell = 0x9C4F4A, Plate = 0x6E3A40, Rim = 0xC87860, Hide = 0xE0A878, Deep = 0xB87E58, Claw = 0xF2E4BC, Ink = 0x20243F,
            Ember = 0xFF8A4A, Gold = 0xFFD070, Nose = 0x7A3A3A;
        var m = new Model();
        var skin = Craft.Fur(Hide, 0xF0C090, Deep, 0xF4CCA0, 28);

        m.Pivots[Limb.Body] = At(0, 0.38f, 0);
        m.Beam(Limb.Body, At(0, 0.36f, -0.36f), At(0, 0.36f, 0.4f), 0.46f, 0.3f, skin);
        // La carapace : des arceaux qui se chevauchent, chacun avec son liseré, ses pointes et sa braise.
        for (var i = 0; i < 5; i++)
        {
            var z = -0.3f + i * 0.15f;
            var w = 0.66f - Math.Abs(i - 2) * 0.06f;
            var h = 0.3f - Math.Abs(i - 2) * 0.03f;
            Func<Pixel, Paint> armour = px =>
            {
                if (px.Face is Face.Left or Face.Right or Face.Top && (px.Face == Face.Top ? px.X : px.X) >= px.Columns - 1) return Rim;
                if (px.Face == Face.Near) return Plate;
                var v = Pelt.Grain(px.X / 2, px.Y / 2, 29 + i, 6);
                if (px.Face == Face.Top) return v == 0 ? Shell : Plate;
                return px.Y >= px.Rows - 2 ? Plate : v == 0 ? Rim : Shell;
            };
            m.Beam(Limb.Body, At(0, 0.46f, z - 0.085f), At(0, 0.49f, z + 0.085f), w, h, armour);
            m.Beam(Limb.Body, At(0, 0.47f + h * 0.4f, z - 0.075f), At(0, 0.5f + h * 0.4f, z + 0.08f), w * 0.62f, h * 0.6f, armour);
            foreach (var side in (float[])[-1, 1])
            {
                m.Flap(Limb.Body, At(side * w * 0.48f, 0.5f, z), At(side * (w * 0.5f + 0.12f), 0.56f, z + 0.1f), Vector3.UnitZ, 0.08f, (t, _, _) => t > 0.6f ? Claw : Rim);
                m.Flap(Limb.Body, At(side * w * 0.3f, 0.47f + h * 0.65f, z), At(side * w * 0.42f, 0.55f + h * 0.85f, z + 0.11f), Vector3.UnitZ, 0.07f, (t, _, _) => t > 0.6f ? Claw : Rim);
            }
            if (i is 1 or 2 or 3)
                m.Box(Limb.Body, At(0, 0.49f + h * 0.72f, z + 0.01f), At(0.08f, 0.07f, 0.09f), px => new Paint(px.Face == Face.Top ? Gold : Ember, true));
        }

        m.Pivots[Limb.Head] = At(0, 0.36f, -0.36f);
        m.Beam(Limb.Head, At(0, 0.37f, -0.33f), At(0, 0.36f, -0.57f), 0.3f, 0.26f, px =>
            Craft.Eye(px, 3, 4, 0x3A2A4A, Plate, false, 2, 2) ?? (px.Face == Face.Top ? (px.X % 3 == 0 ? Rim : Plate) : skin(px)));
        m.Beam(Limb.Head, At(0, 0.33f, -0.55f), At(0, 0.31f, -0.74f), 0.17f, 0.14f, skin);
        m.Box(Limb.Head, At(0, 0.325f, -0.755f), At(0.11f, 0.09f, 0.055f), px => px.Face == Face.Near && px.Y == 1 && px.X is 0 or 3 ? Ink : Nose);
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.11f, 0.47f, -0.42f), At(side * 0.22f, 0.73f, -0.34f), At(1, -0.4f * side, 0), 0.14f,
                (t, s, edge) => edge < 0.025f ? Hide : Nose);
            for (var i = 0; i < 3; i++)
                m.Beam(Limb.Head, At(side * 0.07f, 0.32f, -0.68f + i * 0.03f), At(side * (0.26f - i * 0.02f), 0.3f + i * 0.045f, -0.62f + i * 0.05f), 0.012f, 0.012f, _ => Claw);
        }

        m.Pivots[Limb.Tail] = At(0, 0.34f, 0.36f);
        m.Beam(Limb.Tail, At(0, 0.35f, 0.38f), At(0, 0.3f, 0.57f), 0.18f, 0.16f, px => px.X % 3 == 0 ? Rim : Plate);
        m.Beam(Limb.Tail, At(0, 0.3f, 0.55f), At(0, 0.32f, 0.74f), 0.11f, 0.1f, px => px.X % 3 == 0 ? Rim : Shell);
        m.Box(Limb.Tail, At(0, 0.33f, 0.79f), At(0.14f, 0.14f, 0.14f), px => new Paint((px.X + px.Y) % 3 == 0 ? Gold : Ember, true));

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.27f, z = front ? -0.22f : 0.22f, fat = front ? 1.2f : 1f;
            m.Pivots[limb] = At(side * 0.2f, 0.34f, z);
            m.Beam(limb, At(side * 0.19f, 0.36f, z), At(x, 0.17f, z + 0.03f), 0.16f * fat, 0.16f * fat, skin);
            m.Box(limb, At(x, 0.09f, z), At(0.13f * fat, 0.16f, 0.14f * fat), Pelt.Solid(Deep, Plate, 6));
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(limb, At(x + toe * 0.045f * fat, 0.06f, z - 0.06f), At(x + toe * 0.055f * fat, 0.012f, z - (front ? 0.21f : 0.15f)), 0.036f, 0.036f, _ => Claw);
        }
        return new(Species.Fouisseur, "Fouisseur d'ambre",
            "Creuseur des canyons. Offre-lui des graines : il déterre de l'ambre de braise.", 0.7f, 4f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Goat()
    {
        const int Coat = 0xDDE8F4, Shade = 0xA9BCD6, Light = 0xF6FAFF, Horn = 0x8FFFF0, HornRing = 0x4FC8C0, Hoof = 0x3A4466,
 Nose = 0x5A6488, Rose = 0xE8B8C8;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Shade, Light, 31);
        var legs = new Pelt(Coat, Light, Shade, Hoof, Light, Light, Shade, Shade, Horn, Light);

        m.Pivots[Limb.Body] = At(0, 0.76f, 0);
        m.Beam(Limb.Body, At(0, 0.8f, -0.42f), At(0, 0.77f, 0.0f), 0.44f, 0.46f, fur);
        m.Beam(Limb.Body, At(0, 0.76f, -0.04f), At(0, 0.79f, 0.44f), 0.38f, 0.4f, fur);
        // La toison tombe en mèches sur les flancs et le poitrail.
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 5; i++)
                m.Tuft(Limb.Body, At(side * (i < 3 ? 0.225f : 0.195f), 0.78f, -0.32f + i * 0.17f), At(side * (i < 3 ? 0.27f : 0.235f), 0.48f - i % 2 * 0.05f, -0.26f + i * 0.18f), Vector3.UnitZ, 0.18f, Coat, Light);
        foreach (var side in (float[])[-1, 0, 1])
            m.Tuft(Limb.Body, At(side * 0.11f, 0.84f, -0.42f), At(side * 0.15f, 0.48f, -0.54f), Vector3.UnitX, 0.17f, Coat, Light);

        m.Pivots[Limb.Head] = At(0, 0.98f, -0.38f);
        m.Beam(Limb.Head, At(0, 0.88f, -0.32f), At(0, 1.17f, -0.55f), 0.2f, 0.24f, fur);
        m.Beam(Limb.Head, At(0, 1.21f, -0.45f), At(0, 1.18f, -0.72f), 0.3f, 0.26f, px =>
        {
            // La pupille en barre des chèvres, dans un iris doré, sous une paupière fine.
            if (px.Face is Face.Left or Face.Right)
            {
                int u = px.X - 3, v = px.Y - 4;
                if (v == 2 && u is >= 0 and <= 3 || v == 1 && u == -1) return Nose;
                if (v is 0 or 1 && u is >= 0 and <= 3)
                    return v == 1 && u == 3 ? new Paint(0xFFFFFF, true) : v == 0 && u is 1 or 2 ? (Paint)0x14101E : new Paint(0xFFC850, true);
            }
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 1.14f, -0.7f), At(0, 1.09f, -0.87f), 0.17f, 0.14f, px =>
            px.Face == Face.Far ? px.Y >= px.Rows - 2 && px.X != px.Columns / 2 ? Nose : Light : Craft.Fur(Light, 0xFFFFFF, Coat, Light, 32)(px));
        m.Tuft(Limb.Head, At(0, 1.07f, -0.72f), At(0, 0.86f, -0.66f), Vector3.UnitZ, 0.1f, Light, Shade);
        m.Tuft(Limb.Head, At(0, 1.3f, -0.56f), At(0, 1.42f, -0.72f), Vector3.UnitX, 0.11f, Light, Shade);
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.14f, 1.25f, -0.52f), At(side * 0.42f, 1.2f, -0.45f), Vector3.UnitY, 0.13f,
                (t, s, edge) => edge < 0.025f ? Coat : t < 0.8f ? Rose : Coat);
            // Les cornes annelées s'enroulent vers l'arrière et luisent.
            Vector3[] horn = [At(side * 0.07f, 1.3f, -0.6f), At(side * 0.11f, 1.54f, -0.53f), At(side * 0.17f, 1.63f, -0.35f), At(side * 0.25f, 1.55f, -0.19f), At(side * 0.33f, 1.38f, -0.23f)];
            for (var i = 0; i < 4; i++)
                m.Beam(Limb.Head, horn[i], horn[i + 1], 0.1f - i * 0.02f, 0.1f - i * 0.02f, px => new Paint(px.X % 3 == 0 ? HornRing : Horn, true));
        }

        m.Pivots[Limb.Tail] = At(0, 0.88f, 0.42f);
        m.Beam(Limb.Tail, At(0, 0.86f, 0.42f), At(0, 1.0f, 0.54f), 0.11f, 0.09f, fur);
        foreach (var x in (float[])[-0.08f, 0, 0.08f])
            m.Tuft(Limb.Tail, At(0, 0.96f, 0.5f), At(x * 1.6f, 1.14f - MathF.Abs(x) * 0.6f, 0.66f), Vector3.UnitX, 0.11f, Coat, Light);

        m.Legs(GoatRig, 0.15f, 0.16f, 0.7f, legs, Hoof, Hoof, true);
        return new(Species.Cabri, "Cabri de brume",
            "Bouquetin des pics. Offre-lui une baie : il gratte la roche et trouve du lunargent.", 0.9f, 5.5f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Koi()
    {
        const int Scale = 0x9FD0F0, Pale = 0xD8EEFA, Back = 0x3A4A9C, Fin = 0xC89BFF, Deep = 0x8A5CE0, Spot = 0xFFB070;
        var m = new Model();
        Func<Pixel, Paint> Skin(int salt) => px =>
        {
            if (px.Face == Face.Top) return Pelt.Grain(px.X / 2, px.Y / 2, salt, 4) == 0 ? Spot : Back;
            if (px.Face == Face.Bottom) return Pale;
            if (px.Face is Face.Left or Face.Right && px.Y == px.Rows - 1) return Back;
            if (Pelt.Grain(px.X / 2, px.Y / 2, salt + 1, 5) == 0) return Spot;
            return (px.X + px.Y) % 2 == 0 ? Scale : Pale;
        };
        // Les nageoires : des rayons, et un bord qui luit.
        Func<float, float, float, Paint> Veil = (t, s, edge) =>
            edge < 0.022f ? new(Fin, true) : MathF.Abs(MathF.IEEERemainder(s - t * s * 0.3f, 0.07f)) < 0.012f ? (Paint)Deep : Pelt.Tone(Fin, 0.95f + t * 0.15f);

        m.Pivots[Limb.Body] = At(0, 0.2f, 0);
        m.Beam(Limb.Body, At(0, 0.2f, -0.24f), At(0, 0.21f, 0.1f), 0.2f, 0.28f, Skin(33));
        m.Beam(Limb.Body, At(0, 0.205f, 0.08f), At(0, 0.2f, 0.28f), 0.13f, 0.18f, Skin(35));
        m.Flap(Limb.Body, At(0, 0.32f, -0.12f), At(0, 0.55f, 0.18f), At(0, -0.6f, 0.8f), 0.2f, Veil);
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Body, At(side * 0.09f, 0.14f, -0.1f), At(side * 0.34f, 0.05f, 0.1f), At(0, 0.3f, 1), 0.17f, Veil);
            for (var i = 0; i < 3; i++) m.Box(Limb.Body, At(side * 0.103f, 0.22f, -0.08f + i * 0.09f), At(0.012f, 0.04f, 0.04f), _ => new Paint(Spot, true));
        }

        m.Pivots[Limb.Head] = At(0, 0.2f, -0.22f);
        m.Beam(Limb.Head, At(0, 0.2f, -0.22f), At(0, 0.19f, -0.4f), 0.17f, 0.21f, px =>
            Craft.Eye(px, 2, 3, 0x2A3060, Fin, false, 2, 2) ?? Skin(37)(px));
        m.Box(Limb.Head, At(0, 0.17f, -0.415f), At(0.09f, 0.08f, 0.05f), px => px.Face == Face.Near ? Back : Pale);
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Head, At(side * 0.035f, 0.15f, -0.43f), At(side * 0.11f, 0.11f, -0.47f), 0.016f, 0.016f, _ => Fin);
            m.Beam(Limb.Head, At(side * 0.11f, 0.11f, -0.47f), At(side * 0.14f, 0.04f, -0.38f), 0.012f, 0.012f, _ => Fin);
        }

        m.Pivots[Limb.Tail] = At(0, 0.2f, 0.26f);
        foreach (var up in (float[])[-1, 1])
        {
            // Chaque lobe dans son propre plan, et sans recouvrement : deux voiles confondues scintillaient.
            m.Flap(Limb.Tail, At(up * 0.012f, 0.2f + up * 0.03f, 0.25f), At(up * 0.012f, 0.2f + up * 0.29f, 0.68f), At(0, 1, -up * 0.6f), 0.19f, Veil);
        }
        return new(Species.Carpe, "Carpe-lune", "Poisson des Lacs Miroirs. S'attrape avec un filet de roseaux.", 0.8f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Prowler()
    {
        var m = Shadow();
        return new(Species.Rodeur, "Rôdeur d'ombre", "Hante les profondeurs. Craint la lumière ; frappe-le pour le disperser.", 1.2f, 3.6f, m.Pivots) { Triangles = m.Tris };
    }

    /// <summary>La taille du colosse par rapport au rôdeur.</summary>
    private const float ColossusSize = 2.4f;

    /// <summary>Le grand rôdeur : la même bête, géante, cuirassée d'éclats et couronnée.</summary>
    private static CreatureModel Colossus()
    {
        const int Shade = 0x14101F, Stone = 0x2C2440, Core = 0x9A5CF0, Eye = 0xF2F0FF;
        var m = Shadow();
        Func<Pixel, Paint> shard = px => px.X % 4 == 1 && px.Y % 3 == 1 ? new Paint(Core, true) : Pelt.Grain(px.X, px.Y, 64, 4) == 0 ? Stone : Shade;
        // Des éclats de cristal noir aux épaules et le long de l'échine.
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 3; i++)
            {
                var root = At(side * (0.16f - i * 0.02f), 0.96f - i * 0.03f, -0.34f + i * 0.14f);
                var tip = root + At(side * (0.2f - i * 0.03f), 0.34f - i * 0.06f, 0.12f);
                m.Beam(Limb.Body, root, Vector3.Lerp(root, tip, 0.7f), 0.09f - i * 0.012f, 0.09f - i * 0.012f, shard);
                m.Beam(Limb.Body, Vector3.Lerp(root, tip, 0.65f), tip, 0.04f, 0.04f, _ => new Paint(Core, true));
            }
            // Deux grandes cornes recourbées.
            Vector3[] horn = [At(side * 0.14f, 1.0f, -0.48f), At(side * 0.34f, 1.22f, -0.5f), At(side * 0.42f, 1.34f, -0.72f), At(side * 0.34f, 1.34f, -0.94f)];
            for (var i = 0; i < 3; i++)
                m.Beam(Limb.Head, horn[i], horn[i + 1], 0.1f - i * 0.028f, 0.1f - i * 0.028f, i == 2 ? _ => new Paint(Eye, true) : shard);
        }
        // Le cœur d'ombre qui bat au poitrail.
        m.Box(Limb.Body, At(0, 0.76f, -0.45f), At(0.16f, 0.18f, 0.06f), px => new Paint(px.X is 0 or 4 || px.Y is 0 or 5 ? Core : Eye, true));
        m.Scale(ColossusSize);
        return new(Species.Colosse, "Colosse d'ombre", "Le plus vieux des rôdeurs, haut comme deux Veilleurs. Il frappe fort : garde de la lumière sur toi.",
            1.5f, 4.2f, m.Pivots) { Triangles = m.Tris };
    }

    private static Model Shadow()
    {
        const int Shade = 0x14101F, Smoke = 0x241C34, Edge = 0x3A2A58, Eye = 0xF2F0FF, Core = 0x7A4CC8, Claw = 0x55446E;
        var m = new Model();
        var dark = Craft.Fur(Shade, Smoke, 0x0C0914, Shade, 39);
        var legs = new Pelt(Shade, Smoke, Shade, Shade, Smoke, Smoke, Edge, Edge, Core, Core);
        // Des lambeaux de fumée, translucides à leurs pointes.
        void Wisp(Limb limb, Vector3 root, Vector3 tip, Vector3 across, float width) => m.Tuft(limb, root, tip, across, width, Smoke, Edge);

        m.Pivots[Limb.Body] = At(0, 0.72f, 0);
        m.Beam(Limb.Body, At(0, 0.8f, -0.44f), At(0, 0.74f, -0.06f), 0.42f, 0.44f, px =>
            px.Face is Face.Left or Face.Right && px.X % 4 == 2 && px.Y > 2 && px.Y < px.Rows - 4 ? new(Core, true) : dark(px));
        m.Beam(Limb.Body, At(0, 0.73f, -0.1f), At(0, 0.73f, 0.24f), 0.24f, 0.26f, dark);
        m.Beam(Limb.Body, At(0, 0.73f, 0.2f), At(0, 0.75f, 0.48f), 0.32f, 0.33f, dark);
        for (var i = 0; i < 8; i++)
        {
            var z = -0.42f + i * 0.12f;
            var y = 0.95f - (i is >= 3 and <= 5 ? 0.09f : 0.03f);
            var tall = 0.34f - Math.Abs(i - 1) * 0.022f;
            Wisp(Limb.Body, At(0, y, z), At(0, y + tall, z + tall * 0.75f), Vector3.UnitZ, 0.14f);
            foreach (var side in (float[])[-1, 1])
                if (i % 2 == 0) Wisp(Limb.Body, At(side * 0.13f, y - 0.06f, z), At(side * 0.3f, y + tall * 0.55f, z + 0.2f), Vector3.UnitZ, 0.11f);
        }

        m.Pivots[Limb.Head] = At(0, 0.82f, -0.38f);
        m.Beam(Limb.Head, At(0, 0.86f, -0.34f), At(0, 0.89f, -0.64f), 0.34f, 0.26f, px =>
        {
            // Des yeux en amande, blancs et brûlants.
            if (px.Face is Face.Left or Face.Right && (px.Y == 4 && px.X is >= 5 and <= 8 || px.Y == 5 && px.X is >= 3 and <= 6)) return new(Eye, true);
            if (px.Face == Face.Far && px.Y is 4 or 5 && px.X is 1 or 2 or 8 or 9) return new(Eye, true);
            return dark(px);
        });
        m.Beam(Limb.Head, At(0, 0.85f, -0.62f), At(0, 0.83f, -0.87f), 0.18f, 0.1f, px =>
            px.Face is Face.Left or Face.Right && px.Y == 0 && px.X % 2 == 0 ? new(Eye, true) : dark(px));
        m.Beam(Limb.Head, At(0, 0.73f, -0.52f), At(0, 0.71f, -0.82f), 0.15f, 0.06f, px =>
            px.Face is Face.Left or Face.Right && px.Y == px.Rows - 1 && px.X % 2 == 1 ? new(Eye, true) : px.Face == Face.Top ? Core : dark(px));
        foreach (var side in (float[])[-1, 1])
        {
            Wisp(Limb.Head, At(side * 0.12f, 0.98f, -0.46f), At(side * 0.28f, 1.34f, -0.24f), At(1, 0, side * 0.6f), 0.15f);
            Wisp(Limb.Head, At(side * 0.16f, 0.9f, -0.44f), At(side * 0.44f, 1.04f, -0.16f), Vector3.UnitY, 0.12f);
        }

        m.Pivots[Limb.Tail] = At(0, 0.74f, 0.42f);
        Vector3[] tail = [At(0, 0.74f, 0.44f), At(0, 0.66f, 0.74f), At(0, 0.74f, 1.02f), At(0, 0.92f, 1.2f)];
        for (var i = 0; i < 3; i++)
        {
            m.Beam(Limb.Tail, tail[i], tail[i + 1], 0.15f - i * 0.04f, 0.15f - i * 0.04f, dark);
            var mid = Vector3.Lerp(tail[i], tail[i + 1], 0.5f);
            Wisp(Limb.Tail, mid, mid + At(0, 0.22f - i * 0.03f, 0.18f), Vector3.UnitZ, 0.11f);
        }
        m.Box(Limb.Tail, At(0, 0.95f, 1.23f), At(0.08f, 0.09f, 0.08f), _ => new Paint(Core, true));

        m.Legs(ProwlerRig, 0.16f, 0.25f, 0.55f, legs, Claw, Edge);
        return m;
    }
}
