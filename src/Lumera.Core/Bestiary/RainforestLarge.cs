using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Jungle (suite) : toucan, serpent à plumes, gorille.</summary>
public static partial class Creatures
{
    // ---------- 12. Le Toucan-lanterne : un bec de papier qui éclaire ----------
    private static CreatureModel ToucanLanterneModel()
    {
        const int Coat = 0x1C2244, Light = 0x2E3A6C, Dark = 0x10142C, Bib = 0xFFF2C4, Yellow = 0xFFD838, Red = 0xE8384C,
            Orange = 0xFF8A24, Gold = 0xFFC83C, Frame = 0x6A2A1C, Teal = 0x2CD8C0, Blue = 0x3A8CF0, Ink = 0x0A0A14, Feet = 0x58A8C8;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Coat, 151, 0);
        Paint Breast(Pixel px)
        {
            if (px.Face == Face.Near || px.Face is Face.Left or Face.Right && px.Along < 0.25f)
                return px.Y > px.Rows * 0.45f ? Pelt.Grain(px.X, px.Y, 152, 6) == 0 ? Yellow : Bib : px.Y > px.Rows * 0.3f ? Yellow : px.Y > px.Rows * 0.2f ? Red : fur(px);
            return fur(px);
        }

        m.Pivots[Limb.Body] = At(0, 0.55f, 0);
        m.Beam(Limb.Body, At(0, 0.68f, -0.12f), At(0, 0.44f, 0.18f), 0.34f, 0.36f, Breast);
        Ball(m, Limb.Body, At(0, 0.56f, 0.03f), At(0.38f, 0.34f, 0.34f), Breast);
        // La longue queue, aux plumes de couleurs.
        m.Pivots[Limb.Tail] = At(0, 0.44f, 0.2f);
        foreach (var (x, length, color) in ((float, float, int)[])[(-0.09f, 0.42f, Teal), (-0.045f, 0.54f, Blue), (0, 0.64f, Teal), (0.045f, 0.54f, Blue), (0.09f, 0.42f, Teal)])
        {
            var root = At(x * 0.5f, 0.46f, 0.19f);
            var tip = root + At(x * 0.9f, -length * 0.45f, length * 0.9f);
            m.Flap(Limb.Tail, root, tip, Vector3.UnitX, 0.11f, (t, s, edge) => edge < 0.015f ? Dark : t > 0.75f ? color : MathF.Abs(s) < 0.01f ? Light : Coat);
        }
        m.Tuft(Limb.Tail, At(0, 0.42f, 0.2f), At(0, 0.2f, 0.36f), Vector3.UnitX, 0.2f, Red, Orange);

        m.Pivots[Limb.Head] = At(0, 0.74f, -0.13f);
        m.Box(Limb.Head, At(0, 0.86f, -0.17f), At(0.28f, 0.27f, 0.26f), px =>
        {
            // Un tour d'œil turquoise, un petit œil sombre.
            if (px.Face is Face.Left or Face.Right)
            {
                int u = px.X - 1, v = px.Y - 3;
                if (u is 1 or 2 && v is 1 or 2) return u == 2 && v == 2 ? new Paint(0xFFFFFF, true) : Ink;
                if (u is >= 0 and <= 3 && v is >= 0 and <= 3 && !(u is 0 or 3 && v is 0 or 3)) return new(Teal, true);
                if (px.Y < 3) return Bib;
            }
            if (px.Face == Face.Near && px.Y < 3) return Bib;
            return fur(px);
        });
        // La huppe.
        for (var i = 0; i < 4; i++)
        {
            var root = At(0, 0.98f, -0.24f + i * 0.055f);
            var tip = root + At(0, 0.17f - i * 0.022f, 0.09f + i * 0.035f);
            var color = i % 2 == 0 ? Red : Orange;
            m.Flap(Limb.Head, root, tip, Vector3.UnitZ, 0.065f, (t, s, edge) => new(t > 0.7f ? Yellow : color, t > 0.7f));
        }
        // Le bec : une lanterne de papier, en trois tronçons cerclés.
        Func<Pixel, Paint> Lantern(int salt) => px =>
        {
            if (px.Face is Face.Near or Face.Far) return px.X == 0 || px.X == px.Columns - 1 || px.Y == 0 ? Frame : new Paint(Orange, true);
            if (px.X == 0 || px.X == px.Columns - 1) return Frame;
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 ? Frame : new Paint(Red, true);
            if (px.Face == Face.Bottom) return new(Orange, true);
            var v = (float)px.Y / px.Rows;
            var color = v > 0.7f ? Red : v > 0.45f ? Orange : v > 0.2f ? Gold : Yellow;
            if ((px.X + salt) % 4 == 2) color = Pelt.Mix(color, 0xFFFFFF, 0.45f);
            return new(color, true);
        };
        m.Beam(Limb.Head, At(0, 0.86f, -0.29f), At(0, 0.86f, -0.5f), 0.17f, 0.2f, Lantern(0));
        m.Beam(Limb.Head, At(0, 0.855f, -0.48f), At(0, 0.83f, -0.67f), 0.14f, 0.165f, Lantern(2));
        m.Beam(Limb.Head, At(0, 0.828f, -0.65f), At(0, 0.775f, -0.78f), 0.095f, 0.11f, Lantern(1));
        m.Beam(Limb.Head, At(0, 0.775f, -0.77f), At(0, 0.715f, -0.805f), 0.05f, 0.055f, Flat(Frame));
        m.Beam(Limb.Head, At(0, 0.755f, -0.29f), At(0, 0.74f, -0.62f), 0.09f, 0.045f, px => px.Face == Face.Top ? Frame : px.Along > 0.8f ? Frame : new Paint(Gold, true));
        // Un petit lampion pend au bout du bec.
        m.Beam(Limb.Head, At(0, 0.73f, -0.8f), At(0, 0.66f, -0.8f), 0.012f, 0.012f, Flat(Frame));
        m.Box(Limb.Head, At(0, 0.615f, -0.8f), At(0.07f, 0.085f, 0.07f), px => new Paint(px.Y is 0 or 2 ? Orange : Yellow, true));

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.18f, 0.68f, -0.02f);
            m.Beam(limb, At(side * 0.185f, 0.69f, -0.08f), At(side * 0.2f, 0.63f, 0.12f), 0.06f, 0.09f, fur);
            void Feather(float out_, Vector2 root, Vector2 tip, float width, int main, int end)
            {
                var from = At(side * out_, root.Y, root.X);
                var to = At(side * (out_ + 0.015f), tip.Y, tip.X);
                m.Flap(limb, from, to, Vector3.Cross(to - from, Vector3.UnitX), width,
                    (t, s, edge) => edge < 0.016f ? Dark : t > 0.7f ? end : MathF.Abs(s) < 0.01f ? Light : main);
            }
            for (var i = 0; i < 4; i++)
                Feather(0.21f, new(-0.04f + i * 0.05f, 0.62f), new(0.05f + i * 0.13f, 0.25f + i * 0.05f), 0.11f, Coat, i % 2 == 0 ? Blue : Teal);
            for (var i = 0; i < 3; i++)
                Feather(0.228f, new(-0.07f + i * 0.07f, 0.7f), new(0.02f + i * 0.12f, 0.46f + i * 0.03f), 0.1f, Light, i == 1 ? Yellow : Red);
        }

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            m.Pivots[limb] = At(side * 0.09f, 0.4f, 0.05f);
            m.Beam(limb, At(side * 0.09f, 0.42f, 0.06f), At(side * 0.095f, 0.22f, 0.09f), 0.09f, 0.09f, fur);
            m.Beam(limb, At(side * 0.095f, 0.23f, 0.09f), At(side * 0.095f, 0.03f, 0.02f), 0.038f, 0.038f, Flat(Feet));
            foreach (var (x, z) in ((float, float)[])[(-0.04f, -0.11f), (0.04f, -0.11f), (0, 0.1f)])
                m.Beam(limb, At(side * 0.095f, 0.03f, 0.02f), At(side * 0.095f + x, 0.014f, 0.02f + z), 0.028f, 0.028f, Flat(Feet));
        }

        return new(Species.ToucanLanterne, "Toucan-lanterne",
            "Son bec luit comme un lampion de papier. La nuit, la jungle en est constellée.", 0.7f, 5f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.2f,
            Bob = (anim, f) => anim == Anim.Marche ? MathF.Abs(MathF.Sin(f * 6)) * 0.08f : anim is Anim.Vol or Anim.Fuite ? 0.55f + MathF.Sin(f * 7) * 0.08f : null,
            Moves = (limb, anim, f) =>
            {
                var flying = anim is Anim.Vol or Anim.Fuite;
                var wing = limb == Limb.WingL ? -1f : limb == Limb.WingR ? 1f : 0;
                if (wing != 0)
                    return new(0, 0, wing * (flying ? 1.25f + MathF.Sin(f * 11) * 0.65f : anim == Anim.Curieux ? MathF.Max(0, MathF.Sin(f * 3)) * 0.3f : 0));
                if (flying && limb is Limb.LegFL or Limb.LegFR) return new(-0.9f, 0);
                if (limb == Limb.Tail) return new(MathF.Sin(f * (flying ? 7 : 1.7f)) * 0.08f, 0);
                if (limb == Limb.Head && anim == Anim.Sommeil) return new(-0.55f, 0.25f);
                return null;
            },
        };
    }

    // ---------- 13. Le Serpent-arc à plumes ----------
    private static CreatureModel SerpentPlumesModel()
    {
        const int White = 0xF6FAF0, Ink = 0x14202C, Gold = 0xFFD24A, Rose = 0xFF7A9A;
        int[] rainbow = [0xF0506A, 0xFF8A3C, 0xFFCE3C, 0x8CD448, 0x2CCFA8, 0x2CB4F0, 0x5A78F0, 0x9A62E8, 0xD85AC8];
        var m = new Model();

        // Des écailles dans la couleur du tronçon, fondue avec la suivante, et un ventre clair en bandes.
        Func<Pixel, Paint> Scale(int from, int to) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 3 == 2 ? 0xE0D8B0 : 0xFFF4CC;
            if (px.Face is Face.Left or Face.Right && px.Y < 2) return px.X % 3 == 2 ? 0xE0D8B0 : 0xFFF4CC;
            var color = Pelt.Mix(from, to, px.Face == Face.Near ? 0 : px.Face == Face.Far ? 1 : px.Along);
            if (px.Face == Face.Top && Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1) return px.X % 3 == 0 ? new Paint(White, true) : (Paint)Pelt.Tone(color, 0.75f);
            return Pelt.Scales(px.X, px.Y, color, Pelt.Mix(color, 0xFFFFFF, 0.4f), Pelt.Tone(color, 0.7f));
        };
        // Une paire de plumes couchées de chaque côté d'un tronçon.
        void Plumes(Limb limb, Vector3 at, Vector3 back, float thick, int color, float length)
        {
            back = Vector3.Normalize(back);
            var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, back));
            foreach (var side in (float[])[-1, 1])
            {
                var root = at + right * side * thick * 0.42f + At(0, thick * 0.3f, 0);
                var tip = root + back * length + right * side * length * 0.5f + At(0, length * 0.45f, 0);
                m.Flap(limb, root, tip, back, length * 0.42f, (t, s, edge) => MathF.Abs(s) < 0.01f ? White : t > 0.7f ? Pelt.Mix(color, 0xFFFFFF, 0.55f) : color);
            }
        }

        // Le cou dressé : trois tronçons, puis la tête.
        Vector3[] neck = [At(0, 0.17f, -0.3f), At(0, 0.42f, -0.52f), At(0, 0.74f, -0.52f), At(0, 0.98f, -0.66f)];
        Limb[] up = [Limb.Head, Limb.Neck2, Limb.Neck3];
        float[] girth = [0.21f, 0.185f, 0.165f];
        for (var i = 0; i < 3; i++)
        {
            m.Pivots[up[i]] = neck[i];
            var d = Vector3.Normalize(neck[i + 1] - neck[i]);
            m.Beam(up[i], neck[i] - d * 0.05f, neck[i + 1] + d * 0.05f, girth[i], girth[i], Scale(rainbow[2 - i], rainbow[Math.Max(0, 1 - i)]));
            Plumes(up[i], (neck[i] + neck[i + 1]) / 2, At(0, -0.35f, 1), girth[i], rainbow[2 - i], 0.19f);
        }
        m.Pivots[Limb.Skull] = neck[3];
        m.Box(Limb.Skull, At(0, 1.02f, -0.74f), At(0.24f, 0.18f, 0.22f), px =>
        {
            if (Craft.Eye(px, 2, 2, Gold, Ink, true, 2, 2) is { } eye) return eye;
            if (px.Face == Face.Bottom || px.Face is Face.Left or Face.Right && px.Y < 2) return 0xFFF4CC;
            return Pelt.Scales(px.X, px.Y, rainbow[0], 0xFF8890, 0xB83050);
        });
        m.Beam(Limb.Skull, At(0, 1.01f, -0.83f), At(0, 0.985f, -0.99f), 0.15f, 0.11f, px =>
            px.Face == Face.Bottom || px.Face is Face.Left or Face.Right && px.Y == 0 ? 0xFFF4CC : px.Face == Face.Top && px.X == px.Columns - 2 && px.Y is 1 or 3 ? Ink : Pelt.Scales(px.X, px.Y, rainbow[0], 0xFF8890, 0xB83050));
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Skull, At(0, 0.975f, -0.98f), At(side * 0.05f, 0.95f, -1.13f), Vector3.UnitX, 0.028f, (t, s, edge) => Rose);
        // La grande coiffe de plumes, en éventail.
        for (var i = -3; i <= 3; i++)
        {
            var color = rainbow[(i + 3) % rainbow.Length + (i == 3 ? 1 : 0)];
            var root = At(i * 0.03f, 1.09f, -0.7f);
            var tip = root + At(i * 0.11f, 0.3f - Math.Abs(i) * 0.04f, 0.17f + Math.Abs(i) * 0.02f);
            m.Flap(Limb.Skull, root, tip, At(1, -i * 0.3f, 0), 0.105f,
                (t, s, edge) => MathF.Abs(s) < 0.01f && t < 0.7f ? White : t > 0.62f && t < 0.82f && MathF.Abs(s) < 0.028f ? new Paint(0x2CF0E0, true) : color);
        }
        m.Box(Limb.Skull, At(0, 1.115f, -0.79f), At(0.05f, 0.05f, 0.05f), Shine(0x2CF0E0));

        // Le corps : neuf tronçons en S sur le sol, qui s'affinent.
        var path = new Vector3[10];
        path[0] = neck[0];
        var spot = neck[0];
        for (var i = 1; i < path.Length; i++)
        {
            var bend = MathF.Sin(i * 1.15f - 0.4f) * 0.85f;
            var thick = 0.21f - i * 0.017f;
            spot += At(MathF.Sin(bend) * 0.25f, 0, MathF.Cos(bend) * 0.25f);
            spot.Y = thick * 0.5f + 0.012f;
            path[i] = spot;
        }
        m.Pivots[Limb.Body] = neck[0];
        m.Box(Limb.Body, neck[0], new Vector3(0.22f), Scale(rainbow[2], rainbow[3]));
        for (var i = 0; i < 9; i++)
        {
            var limb = i == 0 ? Limb.Tail : Limb.Tail2 + (i - 1);
            var thick = 0.215f - i * 0.018f;
            m.Pivots[limb] = path[i];
            var d = Vector3.Normalize(path[i + 1] - path[i]);
            var color = rainbow[Math.Min(8, i + 2)];
            m.Beam(limb, path[i] - d * thick * 0.3f, path[i + 1] + d * thick * 0.3f, thick, thick, Scale(color, rainbow[Math.Min(8, i + 3)]));
            Plumes(limb, (path[i] + path[i + 1]) / 2, d, thick, color, 0.15f - i * 0.008f);
        }
        // Le panache de la queue.
        var end = path[9];
        var last = Vector3.Normalize(path[9] - path[8]);
        var side_ = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, last));
        for (var i = -2; i <= 2; i++)
        {
            var tip = end + last * (0.32f - Math.Abs(i) * 0.05f) + side_ * i * 0.11f + At(0, 0.16f - Math.Abs(i) * 0.03f, 0);
            var color = rainbow[(i + 2) * 2];
            m.Flap(Limb.Tail9, end, tip, side_ + At(0, 0.6f, 0), 0.1f, (t, s, edge) => MathF.Abs(s) < 0.01f ? White : new Paint(color, t > 0.7f));
        }

        // Deux petites ailes à la base du cou.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.09f, 0.44f, -0.5f);
            for (var i = 0; i < 6; i++)
            {
                var color = rainbow[i + 1];
                var root = At(side * (0.09f + i * 0.012f), 0.44f - i * 0.008f, -0.5f + i * 0.012f);
                var tip = root + At(side * (0.5f - i * 0.045f), 0.3f - i * 0.085f, 0.1f + i * 0.055f);
                m.Flap(limb, root, tip, At(0, 1, -0.3f), 0.13f, (t, s, edge) => MathF.Abs(s) < 0.01f ? White : edge < 0.015f ? Pelt.Tone(color, 0.7f) : t > 0.72f ? Pelt.Mix(color, 0xFFFFFF, 0.5f) : color);
            }
        }

        return new(Species.SerpentPlumes, "Serpent-arc à plumes",
            "Un arc-en-ciel qui ondule dans les fougères. On dit qu'il suit les averses.", 0.9f, 4.5f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = 0,
            Bob = (anim, f) => anim == Anim.Sommeil ? 0 : anim == Anim.Vol ? 0.6f + MathF.Sin(f * 2) * 0.12f : 0.004f,
            Moves = (limb, anim, f) =>
            {
                var moving = anim is Anim.Marche or Anim.Fuite or Anim.Vol;
                var speed = anim == Anim.Fuite ? 9f : moving ? 5f : 1.4f;
                var wing = limb == Limb.WingL ? -1f : limb == Limb.WingR ? 1f : 0;
                if (wing != 0)
                    return new(0, anim == Anim.Sommeil ? wing * -0.9f : 0,
                        wing * (anim == Anim.Sommeil ? -0.5f : moving ? MathF.Sin(f * (anim == Anim.Marche ? 3 : 8)) * 0.45f : MathF.Sin(f * 1.6f) * 0.12f));
                var tail = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail9 ? limb - Limb.Tail2 + 1 : -1;
                if (tail >= 0)
                    return new(0, MathF.Sin(f * speed - tail * 0.85f) * (anim == Anim.Sommeil ? 0 : moving ? 0.17f : 0.05f) + (anim == Anim.Sommeil ? 0.32f : 0));
                var neckAt = limb switch { Limb.Head => 0, Limb.Neck2 => 1, Limb.Neck3 => 2, Limb.Skull => 3, _ => -1 };
                if (neckAt < 0) return null;
                if (anim == Anim.Sommeil) return new(neckAt switch { 0 => -0.55f, 1 => -0.75f, 2 => 0.1f, _ => 0.9f }, neckAt == 1 ? 0.5f : 0.25f);
                return new(MathF.Sin(f * speed * 0.5f - neckAt * 0.9f) * 0.05f,
                    MathF.Sin(f * (moving ? speed : 0.7f) - neckAt * 0.8f) * (moving ? 0.08f : 0.16f), anim == Anim.Curieux && neckAt == 3 ? MathF.Sin(f * 1.4f) * 0.35f : 0);
            },
        };
    }

    // ---------- 14. Le Gorille de pierre moussue ----------
    private static CreatureModel GorilleMousseModel()
    {
        const int Stone = 0x7E8480, Light = 0x9CA29A, Dark = 0x585E5C, Crack = 0x383C3C, Moss = 0x5E9E3C, Sprig = 0x8CC850,
            Rune = 0x5CF0C0, Core = 0xC8FFE8, Gold = 0xFFD860;
        var m = new Model();
        // Des pierres taillées : des joints, des éclats, et la mousse qui coule du dessus.
        Func<Pixel, Paint> Rock(int salt, float moss = 0.28f) => px =>
        {
            var x = px.X + salt + (int)px.Face * 5;
            var drip = (int)(px.Rows * moss) + Pelt.Grain(x / 2, 0, 161, 4) - 1;
            if (px.Face == Face.Top && moss > 0 || px.Face is not Face.Bottom && px.Y >= px.Rows - drip)
                return Pelt.Grain(x, px.Y, 162, 5) switch { 0 => Sprig, 1 => 0x46782E, _ => Moss };
            if (px.Y == 0 || px.X == 0 || px.Y == px.Rows - 1 && px.Face is Face.Bottom) return Dark;
            var grain = Pelt.Grain(x / 2, px.Y / 2, 163, 9);
            if (Pelt.Grain(x / 5, (px.Y + x) / 4, 164, 17) == 0 && (px.Y + x) % 4 == 0) return Crack;
            return grain < 2 ? Light : grain == 2 ? Dark : Stone;
        };
        void Fern(Limb limb, Vector3 root, float size)
        {
            for (var i = 0; i < 6; i++)
            {
                var way = At(MathF.Cos(i * 1.047f), 0.85f, MathF.Sin(i * 1.047f)) * size;
                Leaf(m, limb, root, root + way, size * 0.55f, At(-way.Z, 0, way.X));
            }
        }

        m.Pivots[Limb.Body] = At(0, 1.0f, 0);
        m.Beam(Limb.Body, At(0, 1.32f, -0.22f), At(0, 0.94f, 0.24f), 0.86f, 0.62f, Rock(0, 0.2f));
        m.Box(Limb.Body, At(0, 1.42f, -0.18f), At(1.02f, 0.46f, 0.52f), Rock(3, 0.35f));
        m.Box(Limb.Body, At(0, 0.83f, 0.3f), At(0.6f, 0.4f, 0.42f), Rock(7, 0.1f));
        // Des rochers sur les épaules et le dos.
        m.Box(Limb.Body, At(-0.3f, 1.7f, -0.14f), At(0.34f, 0.16f, 0.32f), Rock(11, 0.5f));
        m.Box(Limb.Body, At(0.34f, 1.68f, -0.18f), At(0.28f, 0.12f, 0.3f), Rock(13, 0.5f));
        m.Box(Limb.Body, At(0.08f, 1.64f, 0.08f), At(0.3f, 0.14f, 0.24f), Rock(17, 0.5f));
        // Le cœur de cristal, enchâssé dans la poitrine, et ses runes.
        m.Sheet(Limb.Body, At(0, 1.33f, -0.446f), Vector3.UnitX, Vector3.UnitY,
            [new(0, -0.17f), new(0.13f, 0), new(0, 0.15f), new(-0.13f, 0)], (p, edge) => new(edge < 0.03f ? Crack : p.Length() < 0.05f ? Core : Rune, edge >= 0.03f));
        foreach (var side in (float[])[-1, 1])
        {
            m.Sheet(Limb.Body, At(side * 0.3f, 1.36f, -0.447f), Vector3.UnitX, Vector3.UnitY,
                [new(-0.08f, -0.1f), new(0.08f, -0.1f), new(0.08f, 0.1f), new(-0.08f, 0.1f)],
                (p, edge) => edge < 0.03f || MathF.Abs(p.X) < 0.016f && p.Y < 0.04f ? new Paint(Rune, true) : Paint.Empty);
            m.Beam(Limb.Body, At(side * 0.513f, 1.55f, -0.38f), At(side * 0.513f, 1.3f, 0.0f), 0.012f, 0.035f, Shine(Rune));
        }
        Fern(Limb.Body, At(-0.3f, 1.78f, -0.14f), 0.22f);
        Fern(Limb.Body, At(0.1f, 1.71f, 0.1f), 0.17f);
        foreach (var (x, y, z) in ((float, float, float)[])[(0.34f, 1.77f, -0.2f), (0.42f, 1.7f, -0.06f), (-0.1f, 1.67f, -0.3f)])
            Blossom(m, Limb.Body, At(x, y, z), At(x * 0.4f, 1, -0.3f), 0.08f, 0xFFF4F8, 0xFFFFFF, Gold, x * 9);
        Mushroom(m, Limb.Body, At(0.24f, 1.68f, 0.0f), At(0.3f, 1, 0.3f), 0.1f, 0.12f, 0x48C8E8, 0xE8FFFF, true);
        Vine(m, Limb.Body, 0.035f, At(0.2f, 1.66f, 0.1f), At(0.52f, 1.56f, 0.06f), At(0.54f, 1.3f, 0.02f), At(0.47f, 1.08f, 0.06f), At(0.4f, 0.9f, 0.12f));

        m.Pivots[Limb.Head] = At(0, 1.5f, -0.4f);
        m.Box(Limb.Head, At(0, 1.56f, -0.6f), At(0.44f, 0.38f, 0.36f), Rock(19, 0.14f));
        m.Box(Limb.Head, At(0, 1.8f, -0.56f), At(0.26f, 0.12f, 0.3f), Rock(23, 0.5f));
        // L'arcade lourde, les yeux au creux, le mufle.
        m.Box(Limb.Head, At(0, 1.655f, -0.8f), At(0.46f, 0.085f, 0.07f), Rock(29, 0.3f));
        m.Box(Limb.Head, At(0, 1.585f, -0.785f), At(0.38f, 0.07f, 0.015f), px =>
        {
            var x = Math.Min(px.X, px.Columns - 1 - px.X);
            return px.Face == Face.Near && x is 2 or 3 && px.Y == 1 ? new Paint(Rune, true) : (Paint)Crack;
        });
        m.Box(Limb.Head, At(0, 1.47f, -0.82f), At(0.28f, 0.17f, 0.11f), px =>
            px.Face == Face.Near && px.Y == px.Rows - 2 && px.X is 2 or 6 || px.Face == Face.Near && px.Y == 1 && px.X > 0 && px.X < px.Columns - 1 ? Crack : Light);
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Head, At(side * 0.245f, 1.56f, -0.58f), At(0.06f, 0.13f, 0.1f), Rock(31, 0));
        Fern(Limb.Head, At(0, 1.86f, -0.54f), 0.14f);
        // Une barbe de mousse.
        for (var i = -2; i <= 2; i++)
            m.Tuft(Limb.Head, At(i * 0.055f, 1.39f, -0.82f), At(i * 0.08f, 1.2f - (i & 1) * 0.05f, -0.8f), Vector3.UnitX, 0.09f, Moss, Sprig);

        // Les bras énormes, sur lesquels il s'appuie.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            Vector3 top = At(side * 0.6f, 1.44f, -0.22f), elbow = At(side * 0.71f, 0.82f, -0.2f), fist = At(side * 0.66f, 0.2f, -0.42f);
            m.Pivots[limb] = top;
            m.Box(limb, At(side * 0.64f, 1.45f, -0.2f), At(0.36f, 0.36f, 0.42f), Rock(37, 0.45f));
            m.Beam(limb, top, elbow, 0.26f, 0.28f, Rock(41, 0));
            m.Beam(limb, elbow + At(0, 0.06f, 0), fist, 0.33f, 0.35f, Rock(43, 0));
            m.Box(limb, At(side * 0.66f, 0.13f, -0.46f), At(0.36f, 0.26f, 0.34f), Rock(47, 0));
            for (var i = -1; i <= 1; i++)
                m.Box(limb, At(side * 0.66f + i * 0.115f, 0.08f, -0.66f), At(0.1f, 0.15f, 0.09f), Rock(53 + i, 0));
            m.Beam(limb, At(side * 0.81f, 0.72f, -0.18f), At(side * 0.82f, 0.45f, -0.32f), 0.012f, 0.04f, Shine(Rune));
            for (var i = 0; i < 3; i++)
                m.Tuft(limb, At(side * 0.8f, 1.34f, -0.34f + i * 0.14f), At(side * 0.89f, 1.1f - (i & 1) * 0.07f, -0.3f + i * 0.14f), Vector3.UnitZ, 0.14f, Moss, Sprig);
            Fern(limb, At(side * 0.66f, 1.62f, -0.2f), 0.13f);
        }
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            m.Pivots[limb] = At(side * 0.25f, 0.76f, 0.32f);
            m.Beam(limb, At(side * 0.27f, 0.8f, 0.32f), At(side * 0.37f, 0.42f, 0.16f), 0.29f, 0.3f, Rock(59, 0));
            m.Beam(limb, At(side * 0.37f, 0.46f, 0.18f), At(side * 0.36f, 0.1f, 0.34f), 0.23f, 0.24f, Rock(61, 0));
            m.Box(limb, At(side * 0.36f, 0.075f, 0.27f), At(0.29f, 0.15f, 0.38f), Rock(67, 0));
        }

        return new(Species.GorilleMousse, "Gorille de pierre moussue",
            "Un gardien de pierre très doux. Un cœur de cristal bat sous sa mousse.", 0.6f, 3f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.3f,
            Bob = (anim, f) => anim == Anim.Marche ? MathF.Abs(MathF.Sin(f * 3)) * 0.05f : anim == Anim.Fuite ? MathF.Abs(MathF.Sin(f * 6)) * 0.1f : null,
            Moves = (limb, anim, f) =>
            {
                if (limb == Limb.Head)
                    return anim switch
                    {
                        Anim.Sommeil => new(-0.45f, 0),
                        Anim.Curieux => new(0.08f, MathF.Sin(f * 0.9f) * 0.2f, MathF.Sin(f * 1.3f) * 0.25f),
                        _ => new(MathF.Sin(f * 0.8f) * 0.04f, MathF.Sin(f * 0.4f) * 0.35f),
                    };
                if (limb is not (Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR)) return null;
                var front = limb is Limb.LegFL or Limb.LegFR;
                // Assis pour dormir : les bras en avant, les jambes repliées.
                if (anim == Anim.Sommeil) return front ? new(0.42f, 0, limb == Limb.LegFL ? -0.08f : 0.08f) : new(1.1f, 0);
                // Curieux, il se tambourine doucement la poitrine.
                if (anim == Anim.Curieux && front) return new(0.55f + MathF.Max(0, MathF.Sin(f * 6 + (limb == Limb.LegFL ? 0 : MathF.PI))) * 0.3f, 0);
                if (anim is not (Anim.Marche or Anim.Fuite)) return default(LimbPose);
                var swing = MathF.Sin(f * (anim == Anim.Fuite ? 6 : 3) + (limb is Limb.LegFL or Limb.LegBR ? 0 : MathF.PI));
                return new(swing * (front ? 0.24f : 0.3f) * (anim == Anim.Fuite ? 1.6f : 1), 0);
            },
        };
    }
}
