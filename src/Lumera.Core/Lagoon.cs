using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// L'orque des lagons : une bête toute marine, orque par sa robe noire et blanche, raie par ses
/// grandes ailes plates, ses deux cornes de tête et sa longue queue qui ondule.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel Orca()
    {
        const int Black = 0x1D3160, Back = 0x2C4C86, Blue = 0x3D74B8, Sheen = 0x66B4DC, Ink = 0x070B18,
            White = 0xF4FAFF, Foam = 0xD2E8F4, Shade = 0xA8C6DC, Glow = 0x8AFFF0, Coral = 0xFF8C9A, Violet = 0x9A72E8;
        var m = new Model();
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // La robe : dos d'encre aux reflets bleus, ventre blanc, une ligne de lueurs entre les deux.
        Func<Pixel, Paint> Skin(int salt, float white = 0.34f) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 4 == 3 ? Foam : White;
            if (px.Face == Face.Top)
                return Pelt.Grain(px.X / 3, px.Y / 2, salt, 7) == 0 ? Sheen : Pelt.Grain(px.X / 2, px.Y, salt + 1, 4) == 0 ? Black : Back;
            var low = (px.Y + 0.5f) / px.Rows;
            var wave = low - MathF.Sin((px.X + salt * 3) * 0.45f) * 0.07f;
            if (wave < white) return wave > white - 0.14f ? Foam : White;
            if (wave < white + 0.13f) return px.X % 4 == 1 ? new Paint(Glow, true) : (Paint)Blue;
            return Pelt.Grain(px.X / 3, px.Y, salt, 6) == 0 ? Blue : low > 0.8f ? Black : Back;
        };

        // ---------- Le corps : large et plat, fuselé ----------
        m.Pivots[Limb.Body] = P(0, 0.55f, 0);
        m.Beam(Limb.Body, P(0, 0.55f, -0.74f), P(0, 0.57f, -0.3f), 0.64f, 0.54f, Skin(1));
        m.Beam(Limb.Body, P(0, 0.57f, -0.36f), P(0, 0.56f, 0.24f), 0.72f, 0.62f, Skin(2));
        m.Beam(Limb.Body, P(0, 0.56f, 0.18f), P(0, 0.54f, 0.62f), 0.5f, 0.42f, Skin(3));
        // La selle blanche des orques, derrière le grand aileron.
        m.Beam(Limb.Body, P(0, 0.86f, 0.08f), P(0, 0.79f, 0.42f), 0.36f, 0.06f,
            px => px.Face == Face.Top && (px.X + px.Y) % 5 != 0 ? Shade : Back);
        // Le grand aileron, en trois tronçons qui se recourbent.
        Vector3[] fin = [P(0, 0.82f, -0.04f), P(0, 1.18f, 0.12f), P(0, 1.44f, 0.32f), P(0, 1.56f, 0.54f)];
        float[] thick = [0.09f, 0.07f, 0.045f], deep = [0.34f, 0.22f, 0.11f];
        for (var i = 0; i < 3; i++)
            m.Beam(Limb.Body, fin[i] - Vector3.Normalize(fin[i + 1] - fin[i]) * 0.04f, fin[i + 1], thick[i], deep[i],
                px => px.Y == 0 ? new Paint(Glow, true) : Pelt.Grain(px.X, px.Y, 8, 5) == 0 ? Blue : Black);

        // ---------- Les ailes de raie ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            var root = P(side * 0.32f, 0.56f, -0.46f);
            m.Pivots[limb] = root;
            Vector2[] outline =
            [
                new(0, -0.1f), new(0.4f, -0.05f), new(0.88f, 0.16f), new(1.28f, 0.44f), new(1.56f, 0.8f),
                new(1.12f, 0.78f), new(0.8f, 0.94f), new(0.5f, 0.88f), new(0.28f, 1.08f), new(0, 1.0f),
            ];
            // L'aile est un volume plein : deux faces qui se rapprochent vers la pointe, et une tranche
            // tout autour. Aucun vide visible, quel que soit l'angle.
            static float Half(float span) => 0.085f - span * 0.037f;
            var slope = new Vector3(0, 0.037f, 0);
            m.Sheet(limb, root + P(0, Half(0), 0), P(side, 0, 0) - slope, Vector3.UnitZ, outline, (p, edge) =>
            {
                if (edge < 0.04f) return new Paint(Glow, true);
                if (edge < 0.09f) return Blue;
                if (Vector2.Distance(p, new(0.34f, 0.24f)) < 0.11f - MathF.Max(0, p.Y - 0.24f) * 0.3f) return White;
                var cell = Pelt.Grain((int)(p.X * 11), (int)(p.Y * 11), 12, 14);
                if (cell == 0) return new Paint(Glow, true);
                if (cell == 1) return Sheen;
                return MathF.Abs(MathF.IEEERemainder(p.Y - p.X * 0.55f, 0.2f)) < 0.022f ? Black : Back;
            });
            m.Sheet(limb, root - P(0, Half(0), 0), P(side, 0, 0) + slope, Vector3.UnitZ, outline, (p, edge) =>
                edge < 0.04f ? new Paint(Glow, true) : p.X > 0.9f ? Blue : edge < 0.1f ? Shade
                : Pelt.Grain((int)(p.X * 16), (int)(p.Y * 16), 13, 9) == 0 ? Foam : White);
            for (var i = 0; i + 1 < outline.Length; i++)
            {
                Vector2 from = outline[i], to = outline[i + 1];
                var length = Vector2.Distance(from, to);
                var along = P(side * (to.X - from.X), 0, to.Y - from.Y) / length;
                float h0 = Half(from.X), h1 = Half(to.X);
                Vector2[] wall = [new(0, -h0), new(length, -h1), new(length, h1), new(0, h0)];
                m.Sheet(limb, root + P(side * from.X, 0, from.Y), along, Vector3.UnitY, wall, (p, _) =>
                    p.Y > 0.012f ? Back : p.Y < -0.012f ? (Paint)Shade : (int)(p.X * 16) % 3 == 0 ? new Paint(Glow, true) : Blue);
            }
        }

        // ---------- La tête : front rond, tache blanche, cornes de raie ----------
        m.Pivots[Limb.Head] = P(0, 0.56f, -0.7f);
        m.Beam(Limb.Head, P(0, 0.58f, -0.68f), P(0, 0.56f, -1.04f), 0.56f, 0.48f, px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                int x = px.X - (px.Columns - 6), y = px.Y - px.Rows / 2;
                // La tache blanche des orques, au-dessus et en arrière de l'œil.
                if (y is 1 or 2 && x is >= -4 and <= 0 && !(x is -4 && y == 2)) return White;
                if (y == -1 && x is >= 1 and <= 3 || y == -2 && x == 2) return x == 3 && y == -1 ? new Paint(0xFFFFFF, true) : new Paint(Glow, true);
                if (y == 0 && x is >= 0 and <= 4) return Ink;
                return px.Y < px.Rows / 3 ? White : Pelt.Grain(px.X / 3, px.Y, 14, 6) == 0 ? Blue : Black;
            }
            return Skin(15)(px);
        });
        m.Beam(Limb.Head, P(0, 0.6f, -1.0f), P(0, 0.57f, -1.2f), 0.44f, 0.3f, px =>
            px.Face == Face.Bottom ? White : px.Face == Face.Far ? px.Y < px.Rows / 2 - 1 ? White : px.Y == px.Rows / 2 - 1 ? Ink : Black
            : px.Face == Face.Top ? Back : px.Y < px.Rows / 2 - 1 ? White : px.Y == px.Rows / 2 - 1 ? Ink : Black);
        // La mâchoire blanche.
        m.Beam(Limb.Head, P(0, 0.34f, -0.72f), P(0, 0.37f, -1.14f), 0.42f, 0.1f, px => px.Face == Face.Top ? Coral : White);
        foreach (var side in (float[])[-1, 1])
        {
            // Les deux cornes de tête, enroulées vers l'avant.
            Vector3[] horn = [P(side * 0.25f, 0.55f, -1.0f), P(side * 0.32f, 0.53f, -1.28f), P(side * 0.27f, 0.47f, -1.46f), P(side * 0.19f, 0.4f, -1.5f)];
            float[] girth = [0.13f, 0.095f, 0.06f];
            for (var i = 0; i < 3; i++)
                m.Beam(Limb.Head, horn[i], horn[i + 1], girth[i], girth[i], i == 2 ? _ => new Paint(Glow, true) : Skin(16 + i, 0.45f));
            // De longues moustaches à perle.
            m.Beam(Limb.Head, P(side * 0.2f, 0.42f, -1.02f), P(side * 0.44f, 0.28f, -0.86f), 0.025f, 0.025f, _ => Violet);
            m.Box(Limb.Head, P(side * 0.45f, 0.26f, -0.84f), P(0.07f, 0.07f, 0.07f), _ => new Paint(Coral, true));
        }

        // ---------- La longue queue et sa nageoire à plat ----------
        Vector3[] tail =
        [
            P(0, 0.54f, 0.58f), P(0, 0.55f, 0.84f), P(0, 0.55f, 1.08f), P(0, 0.55f, 1.3f),
            P(0, 0.55f, 1.52f), P(0, 0.55f, 1.74f), P(0, 0.55f, 1.96f),
        ];
        float[] wide = [0.34f, 0.26f, 0.2f, 0.15f, 0.12f, 0.095f];
        for (var i = 0; i < wide.Length; i++)
        {
            var joint = Spine.TailJoint(i);
            if (i == 0 || i >= 3) m.Pivots[joint] = tail[i];
            m.Beam(joint, tail[i] - P(0, 0, 0.05f), tail[i + 1] + P(0, 0, 0.02f), wide[i], wide[i] * 0.8f, Skin(20 + i));
        }
        var last = Spine.TailJoint(wide.Length - 1);
        foreach (var side in (float[])[-1, 1])
            m.Sheet(last, tail[^1] - P(0, 0, 0.08f), P(side, 0, 0), Vector3.UnitZ,
                [new(0, -0.04f), new(0.3f, 0.12f), new(0.56f, 0.36f), new(0.3f, 0.32f), new(0.1f, 0.24f), new(0, 0.16f)],
                (p, edge) => edge < 0.035f ? new Paint(Glow, true) : MathF.Abs(p.Y - p.X * 0.55f - 0.05f) < 0.02f ? Violet : Back);

        return new(Species.Orque, "Orque des lagons",
            "Grande bête marine aux ailes de raie, douce avec qui l'apprivoise : nage vite et partage son air. Aime le nectar.",
            1.6f, 11f, m.Pivots) { Triangles = m.Tris };
    }
}
