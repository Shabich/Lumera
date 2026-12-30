using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Abysses. Quinze bêtes des fonds, qui luisent dans le noir.</summary>
public static partial class Creatures
{
    private static CreatureModel[] AbyssBeasts() =>
    [
        MeduseCathedraleModel(), NautileSpiraleModel(), DragonVarechModel(), BenitierModel(), NudibrancheModel(), BernardCitadelleModel(),
        OursinAstreModel(), CalmarEncreModel(), AnguilleFoudreModel(), ScaphandrierModel(), VerCheminéeModel(),
        BaudroieLanterneModel(), ChapeletGouffresModel(), RaieConstellationModel(), LampyreModel(),
    ];

    private static float Sn(float x) => MathF.Sin(x);
    private static float Snap(float x) => MathF.Pow(MathF.Max(0, MathF.Sin(x)), 3);

    /// <summary>Des grains de deux couleurs, avec parfois un point qui luit.</summary>
    private static Func<Pixel, Paint> Speckle(int main, int dark, int spot, int salt, int rare = 40) => px =>
        Pelt.Grain(px.X + (int)px.Face * 31, px.Y, salt, rare) == 0 ? new Paint(spot, true)
        : Pelt.Grain(px.X / 2 + (int)px.Face * 17, px.Y / 2, salt + 1, 4) == 0 ? dark : main;

    private static void Pivot(Model m, Vector3 at, params Limb[] limbs)
    {
        foreach (var limb in limbs) m.Pivots[limb] = at;
    }

    // ---------- Méduse-cathédrale ----------

    private static CreatureModel MeduseCathedraleModel()
    {
        const int Violet = 0x5A3AA8, Deep = 0x35207A, Teal = 0x58F0E0, Rose = 0xF088D8, Pale = 0xC8B8F8, Gold = 0xFFD870;
        var m = new Model { Dot = 1 / 16f };
        Pivot(m, At(0, 2.6f, 0), Limb.Body);
        // La cloche : quatre étages, nervurés comme une voûte, ajourés au bord.
        Func<Pixel, Paint> Bell(int rows) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 3 == 0 || px.Y % 3 == 0 ? new Paint(Rose, true) : Deep;
            var rib = px.Face == Face.Top ? px.X % 6 == 0 || px.Y % 6 == 0 : px.X % 5 == 0;
            if (rib) return new Paint(Teal, true);
            if (px.Face is not (Face.Top or Face.Bottom) && px.Y == 0 && rows == 0) return px.X % 2 == 0 ? Paint.Empty : new Paint(Gold, true);
            return (px.X / 2 + px.Y / 2) % 3 == 0 ? Deep : Violet;
        };
        m.Box(Limb.Body, At(0, 2.35f, 0), At(2.2f, 0.34f, 2.2f), Bell(0));
        m.Box(Limb.Body, At(0, 2.64f, 0), At(1.9f, 0.3f, 1.9f), Bell(1));
        m.Box(Limb.Body, At(0, 2.9f, 0), At(1.45f, 0.26f, 1.45f), Bell(2));
        m.Box(Limb.Body, At(0, 3.1f, 0), At(0.85f, 0.18f, 0.85f), Bell(3));
        m.Box(Limb.Body, At(0, 3.26f, 0), At(0.14f, 0.18f, 0.14f), Shine(Gold));
        // La lanterne au cœur, sous la cloche.
        m.Box(Limb.Body, At(0, 2.05f, 0), At(0.42f, 0.3f, 0.42f), Speckle(Gold, 0xF0A040, 0xFFFFE0, 3, 6));
        m.Box(Limb.Body, At(0, 1.84f, 0), At(0.2f, 0.14f, 0.2f), Shine(0xFFF4C0));
        // Huit longs rubans et leurs perles de lumière.
        Limb[] ribbons = [Limb.LegFL, Limb.LegFR, Limb.LegBL, Limb.LegBR, Limb.ArmL, Limb.ArmR, Limb.WingL, Limb.WingR];
        for (var i = 0; i < 8; i++)
        {
            var a = i * MathF.Tau / 8;
            float x = MathF.Cos(a) * 0.9f, z = MathF.Sin(a) * 0.9f, length = i % 2 == 0 ? 2.1f : 1.5f;
            Pivot(m, At(x, 2.2f, z), ribbons[i]);
            var k = i;
            m.Sheet(ribbons[i], At(x, 2.2f, z), Vector3.Normalize(At(-MathF.Sin(a), 0, MathF.Cos(a))), Vector3.UnitY,
                [new(-0.14f, 0), new(0.14f, 0), new(0.06f, -length * 0.35f), new(0.13f, -length * 0.6f), new(0.02f, -length), new(-0.08f, -length * 0.55f), new(-0.02f, -length * 0.3f)],
                (p, edge) => edge < 0.03f ? new Paint(k % 2 == 0 ? Teal : Rose, true) : (Paint)(p.Y < -length * 0.6f ? Pale : Violet));
            m.Box(ribbons[i], At(x, 2.2f - length, z), At(0.09f, 0.09f, 0.09f), Shine(k % 2 == 0 ? Teal : Rose));
        }
        return new(Species.MeduseCathedrale, "Méduse-cathédrale", "Une nef vivante qui monte et descend sans hâte, sa lanterne au cœur.", 0.6f, 1.4f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb == Limb.Body ? default(LimbPose)
                : new LimbPose(Sn(t * 1.6f + (int)limb) * 0.22f, 0, Sn(t * 1.2f + (int)limb * 2) * 0.14f),
            Bob = (_, t) => Sn(t * 1.1f) * 0.22f,
        };
    }

    // ---------- Nautile à spirale ----------

    private static CreatureModel NautileSpiraleModel()
    {
        const int Cream = 0xF4E4C8, Amber = 0xD87838, Brown = 0x8A4024, Skin = 0xC890B8, Dark = 0x7A4878, Glow = 0x78F8E8;
        var m = new Model();
        Pivot(m, At(0, 0.75f, 0), Limb.Body);
        // La coquille : des anneaux de plus en plus petits qui s'enroulent vers le centre.
        for (var i = 0; i < 17; i++)
        {
            var t = i / 16f;
            var a = -0.5f + t * MathF.Tau * 1.25f;
            var radius = 0.56f * (1 - t * 0.78f);
            var size = 0.46f * (1 - t * 0.68f);
            var k = i;
            // De larges bandes, un anneau sur deux, pour que la spirale se lise de loin ; le flanc se creuse au centre.
            m.Box(Limb.Body, At(0, 0.8f + MathF.Sin(a) * radius, 0.1f + MathF.Cos(a) * radius), At(0.5f - i * 0.022f, size, size),
                px => px.X == 0 || px.Y == 0 ? Brown : k % 3 == 0 ? Amber : (Paint)Cream);
        }
        m.Box(Limb.Body, At(0, 0.8f, 0.1f), At(0.12f, 0.42f, 0.42f), px => (px.X + px.Y) % 3 == 0 ? Amber : (Paint)Brown);
        m.Box(Limb.Body, At(0, 0.8f, 0.1f), At(0.34f, 0.1f, 0.1f), Shine(0xFFF0D0));
        // La tête, l'œil et la couronne de filaments.
        Pivot(m, At(0, 0.55f, -0.3f), Limb.Head);
        m.Box(Limb.Head, At(0, 0.52f, -0.46f), At(0.34f, 0.28f, 0.26f), Speckle(Skin, Dark, Glow, 11));
        m.Box(Limb.Head, At(0, 0.69f, -0.44f), At(0.38f, 0.07f, 0.3f), Speckle(Brown, Amber, Cream, 12, 14));
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Head, At(side * 0.176f, 0.55f, -0.46f), At(0.02f, 0.1f, 0.12f), px => px.Y == px.Rows - 1 ? new Paint(0xFFFFFF, true) : px.X == 1 ? 0x140C20 : new Paint(0xF0B840, true));
        Limb[] arms = [Limb.ArmL, Limb.ArmR, Limb.LegFL, Limb.LegFR, Limb.Tail];
        for (var i = 0; i < 9; i++)
        {
            var x = (i - 4) * 0.035f;
            var y = 0.42f + Math.Abs(i - 4) * 0.012f + i % 2 * 0.05f;
            var limb = arms[i % arms.Length];
            if (!m.Pivots.ContainsKey(limb)) Pivot(m, At(x, y, -0.56f), limb);
            m.Beam(limb, At(x, y, -0.56f), At(x * 2.6f, y - 0.14f - i % 3 * 0.05f, -0.86f - i % 2 * 0.1f), 0.04f, 0.04f,
                px => px.Along > 0.8f ? new Paint(Glow, true) : (Paint)(px.X % 3 == 0 ? Dark : Skin));
        }
        return new(Species.NautileSpirale, "Nautile à spirale", "Dérive à reculons en faisant onduler sa barbe de filaments.", 0.8f, 2.4f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb is Limb.Body ? default(LimbPose) : limb == Limb.Head ? new LimbPose(Sn(t * 1.3f) * 0.05f, 0)
                : new LimbPose(Sn(t * 3 + (int)limb) * 0.2f, Sn(t * 2 + (int)limb * 1.7f) * 0.25f),
            Bob = (_, t) => Sn(t * 1.4f) * 0.1f,
        };
    }

    // ---------- Dragon de varech ----------

    private static CreatureModel DragonVarechModel()
    {
        const int Gold = 0xD8B848, Olive = 0x7A8A2A, Moss = 0x4A6A24, Leaf = 0x9CC03C, Cream = 0xF4E8A8, Glow = 0xE8FF90;
        var m = new Model();
        var skin = Speckle(Gold, Olive, Glow, 21, 34);
        Func<Vector2, float, Paint> leaf = (p, edge) => edge < 0.018f ? Moss : MathF.Abs(p.Y) < 0.014f ? Cream : Leaf;
        void Frond(Limb limb, Vector3 root, Vector3 way, float length)
        {
            way = Vector3.Normalize(way);
            var up = Vector3.Normalize(Vector3.Cross(MathF.Abs(way.X) > 0.9f ? Vector3.UnitZ : Vector3.UnitX, way));
            m.Beam(limb, root, root + way * length * 0.45f, 0.03f, 0.03f, _ => Olive);
            m.Sheet(limb, root + way * length * 0.4f, way, up,
                [new(0, 0), new(length * 0.2f, 0.11f), new(length * 0.45f, 0.05f), new(length * 0.7f, 0), new(length * 0.45f, -0.12f), new(length * 0.2f, -0.06f)], leaf);
        }
        Pivot(m, At(0, 0.8f, 0), Limb.Body);
        m.Beam(Limb.Body, At(0, 0.78f, -0.34f), At(0, 0.86f, 0.12f), 0.2f, 0.3f, skin);
        m.Beam(Limb.Body, At(0, 0.86f, 0.1f), At(0, 0.72f, 0.4f), 0.16f, 0.22f, skin);
        Frond(Limb.Body, At(0, 1.0f, -0.1f), At(0, 1, 0.5f), 0.55f);
        foreach (var side in (float[])[-1, 1]) Frond(Limb.Body, At(side * 0.09f, 0.78f, -0.2f), At(side, -0.5f, 0.3f), 0.55f);
        // Le cou qui remonte, la tête au long museau.
        Pivot(m, At(0, 0.86f, -0.3f), Limb.Head);
        m.Beam(Limb.Head, At(0, 0.82f, -0.3f), At(0, 1.18f, -0.52f), 0.14f, 0.15f, skin);
        m.Box(Limb.Head, At(0, 1.24f, -0.6f), At(0.18f, 0.17f, 0.22f), skin);
        m.Beam(Limb.Head, At(0, 1.21f, -0.68f), At(0, 1.13f, -1.0f), 0.065f, 0.065f, px => px.Along > 0.86f ? Moss : (Paint)Gold);
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Head, At(side * 0.095f, 1.27f, -0.63f), At(0.015f, 0.07f, 0.07f), px => px.X == 0 && px.Y == 1 ? new Paint(0xFFFFFF, true) : 0x241808);
        Frond(Limb.Head, At(0, 1.32f, -0.55f), At(0, 1, 0.35f), 0.44f);
        Frond(Limb.Head, At(0, 1.02f, -0.42f), At(0, 0.3f, 1), 0.4f);
        // La queue en crosse.
        Pivot(m, At(0, 0.72f, 0.4f), Limb.Tail);
        m.Beam(Limb.Tail, At(0, 0.72f, 0.38f), At(0, 0.5f, 0.66f), 0.11f, 0.13f, skin);
        Frond(Limb.Tail, At(0, 0.6f, 0.55f), At(0, 1, 0.8f), 0.5f);
        Pivot(m, At(0, 0.5f, 0.66f), Limb.Tail2);
        m.Beam(Limb.Tail2, At(0, 0.5f, 0.64f), At(0, 0.3f, 0.78f), 0.07f, 0.08f, skin);
        m.Beam(Limb.Tail2, At(0, 0.3f, 0.78f), At(0, 0.22f, 0.64f), 0.05f, 0.05f, skin);
        m.Beam(Limb.Tail2, At(0, 0.22f, 0.64f), At(0, 0.3f, 0.57f), 0.035f, 0.035f, _ => Olive);
        Frond(Limb.Tail2, At(0, 0.3f, 0.78f), At(0, -0.4f, 1), 0.42f);
        m.Scale(1.25f);
        return new(Species.DragonVarech, "Dragon de varech", "Se confond avec les frondes ; on le devine à ses points de lumière.", 0.7f, 2.2f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb switch
            {
                Limb.Body => default(LimbPose),
                Limb.Head => new LimbPose(Sn(t * 1.5f) * 0.1f + (anim == Anim.Curieux ? 0.15f : 0), Sn(t * 0.7f) * 0.2f),
                _ => new LimbPose(Sn(t * 1.8f - (int)limb) * 0.16f, Sn(t * 1.3f - (int)limb) * 0.2f),
            },
            Bob = (_, t) => Sn(t * 1.2f) * 0.09f,
        };
    }

    // ---------- Bénitier dormeur ----------

    private static CreatureModel BenitierModel()
    {
        const int Shell = 0xD8C8E0, Ridge = 0x9A82B8, Inner = 0xF4ECF8, Mantle = 0x1E8AA8, Blue = 0x2858C8, Glow = 0x78F8D8, Pearl = 0xF8F4FF;
        var m = new Model { Dot = 1 / 16f };
        Pivot(m, At(0, 0.3f, 0), Limb.Body);
        Pivot(m, At(0, 0.6f, 0.62f), Limb.Head);
        var hinge = 0.62f;
        // Chaque valve : des côtes en éventail depuis la charnière, au bord ondulé.
        foreach (var upper in (bool[])[false, true])
        {
            var limb = upper ? Limb.Head : Limb.Body;
            for (var i = -3; i <= 3; i++)
            {
                var a = i * 0.27f;
                var length = 1.35f - Math.Abs(i) * 0.09f;
                var dir = At(MathF.Sin(a), 0, -MathF.Cos(a));
                var from = At(0, upper ? 0.66f : 0.2f, hinge);
                var mid = from + dir * length * 0.6f + At(0, upper ? 0.3f : -0.14f, 0);
                var to = from + dir * length + At(0, upper ? (i % 2 == 0 ? -0.02f : 0.08f) : (i % 2 == 0 ? 0.36f : 0.28f), 0);
                var color = i % 2 == 0 ? Shell : Ridge;
                Func<Pixel, Paint> paint = px =>
                    px.Face == (upper ? Face.Bottom : Face.Top) ? Inner : px.Y % 4 == 0 && px.X % 3 == 0 ? Ridge : (Paint)color;
                m.Beam(limb, from, mid, 0.34f, 0.16f + Math.Abs(i) % 2 * 0.02f, paint);
                m.Beam(limb, mid, to, 0.36f, 0.14f, paint);
            }
        }
        // Le manteau ourlé, constellé, et la perle.
        var mantle = Speckle(Mantle, Blue, Glow, 31, 9);
        m.Box(Limb.Body, At(0, 0.28f, 0.05f), At(1.05f, 0.14f, 0.9f), mantle);
        foreach (var side in (float[])[-1, 1])
            m.Beam(Limb.Body, At(side * 0.3f, 0.34f, 0.45f), At(side * 0.55f, 0.42f, -0.48f), 0.16f, 0.14f, mantle);
        m.Beam(Limb.Body, At(-0.45f, 0.38f, -0.5f), At(0.45f, 0.38f, -0.5f), 0.16f, 0.14f, mantle);
        Ball(m, Limb.Body, At(0, 0.46f, 0.08f), At(0.28f, 0.28f, 0.28f), px => new Paint(px.Face == Face.Top && px.X < 2 ? 0xFFFFFF : Pearl, true));
        return new(Species.Benitier, "Bénitier dormeur", "Entrouvert sur sa perle. Il claque sur les doigts trop curieux.", 0, 0, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = 0,
            Moves = (limb, anim, t) => limb != Limb.Head ? default(LimbPose)
                : anim == Anim.Curieux ? new LimbPose(0.6f * (1 - Snap(t * 6)), 0)
                : anim == Anim.Sommeil ? new LimbPose(0.02f, 0) : new LimbPose(0.22f + Sn(t * 1.1f) * 0.14f, 0),
            Bob = (_, _) => 0,
        };
    }

    // ---------- Limace de soie ----------

    private static CreatureModel NudibrancheModel()
    {
        const int Blue = 0x2848C0, Deep = 0x182878, Orange = 0xFF9838, Yellow = 0xFFE068, Rose = 0xF85890, White = 0xFFF4E8;
        var m = new Model();
        Func<Pixel, Paint> skin = px =>
            px.Face == Face.Bottom ? 0xF8C8A0
            : px.Face == Face.Top && (px.Y == px.Rows / 2 || px.X % 7 == 3 && Math.Abs(px.Y - px.Rows / 2) < 3) ? new Paint(Yellow, true)
            : px.Y == 0 && px.Face is Face.Left or Face.Right ? new Paint(Orange, true)
            : Pelt.Grain(px.X / 2, px.Y / 2, 41, 6) == 0 ? Deep : Blue;
        Pivot(m, At(0, 0.2f, 0), Limb.Body);
        m.Box(Limb.Body, At(0, 0.17f, 0), At(0.4f, 0.24f, 0.8f), skin);
        m.Box(Limb.Body, At(0, 0.3f, -0.05f), At(0.28f, 0.1f, 0.55f), skin);
        // La jupe ondulée de chaque côté.
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 6; i++)
                m.Box(Limb.Body, At(side * (0.23f + i % 2 * 0.04f), 0.07f + i % 2 * 0.03f, -0.34f + i * 0.14f), At(0.1f, 0.06f, 0.14f), px => new Paint(i % 2 == 0 ? Orange : Rose, px.Face == Face.Top));
        Pivot(m, At(0, 0.2f, -0.4f), Limb.Head);
        m.Box(Limb.Head, At(0, 0.19f, -0.5f), At(0.32f, 0.22f, 0.24f), skin);
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Head, At(side * 0.09f, 0.28f, -0.52f), At(side * 0.14f, 0.54f, -0.58f), 0.06f, 0.06f, px => new Paint(px.Along > 0.6f ? Rose : px.Y % 2 == 0 ? White : Orange, px.Along > 0.6f));
            m.Box(Limb.Head, At(side * 0.165f, 0.22f, -0.56f), At(0.015f, 0.05f, 0.05f), _ => 0x0C0A18);
        }
        // Le panache de branchies, sur l'arrière du dos.
        Pivot(m, At(0, 0.34f, 0.22f), Limb.Tail);
        for (var i = 0; i < 7; i++)
        {
            var a = i * MathF.Tau / 7;
            m.Beam(Limb.Tail, At(0, 0.3f, 0.22f), At(MathF.Cos(a) * 0.2f, 0.62f + i % 2 * 0.06f, 0.24f + MathF.Sin(a) * 0.2f), 0.05f, 0.05f,
                px => px.Along > 0.75f ? new Paint(Yellow, true) : (Paint)(px.Y % 2 == 0 ? Rose : Orange));
        }
        m.Beam(Limb.Body, At(0, 0.14f, 0.38f), At(0, 0.1f, 0.66f), 0.18f, 0.1f, skin);
        m.Scale(1.35f);
        return new(Species.Nudibranche, "Limace de soie", "Glisse sur le sable en agitant son panache ; rien ne la presse.", 0.35f, 0.7f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb switch
            {
                Limb.Body => default(LimbPose),
                Limb.Head => new LimbPose(Sn(t * 2) * 0.08f, Sn(t * 1.1f) * 0.25f),
                _ => new LimbPose(Sn(t * 2.4f) * 0.12f, Sn(t * 1.7f) * 0.5f),
            },
            Bob = (_, t) => Sn(t * 2.2f) * 0.012f,
        };
    }

    // ---------- Bernard-citadelle ----------

    private static CreatureModel BernardCitadelleModel()
    {
        const int Red = 0xD8583C, Dark = 0x8A2C28, Pale = 0xF8C8A0, Stone = 0xC8B8D8, Shade = 0x8A7AA8, Roof = 0x38A8B0, Lamp = 0xFFD868;
        var m = new Model { Dot = 1 / 16f };
        var shell = Speckle(Red, Dark, Pale, 51, 16);
        Pivot(m, At(0, 0.45f, 0), Limb.Body);
        m.Box(Limb.Body, At(0, 0.42f, -0.2f), At(0.62f, 0.3f, 0.6f), shell);
        // La tour-coquille sur son dos : trois étages à fenêtres allumées.
        Func<Pixel, Paint> Tower(int salt) => px =>
            px.Face is Face.Top or Face.Bottom ? Shade
            : px.X % 5 is 2 && px.Y > 1 && px.Y < px.Rows - 2 ? new Paint(Lamp, true)
            : px.Y == px.Rows - 1 ? Roof : Pelt.Grain(px.X / 2, px.Y / 2, salt, 5) == 0 ? Shade : Stone;
        m.Box(Limb.Body, At(0, 0.82f, 0.22f), At(1.0f, 0.55f, 0.95f), Tower(52));
        m.Box(Limb.Body, At(0.04f, 1.34f, 0.28f), At(0.72f, 0.5f, 0.7f), Tower(53));
        m.Box(Limb.Body, At(0.08f, 1.8f, 0.32f), At(0.46f, 0.44f, 0.46f), Tower(54));
        m.Beam(Limb.Body, At(0.08f, 2.0f, 0.32f), At(0.14f, 2.34f, 0.38f), 0.28f, 0.28f, px => px.Y % 3 == 0 ? Pale : (Paint)Roof);
        m.Box(Limb.Body, At(0.15f, 2.42f, 0.39f), At(0.11f, 0.11f, 0.11f), Shine(Lamp));
        // Des coraux ont poussé sur le toit du premier étage.
        foreach (var (x, z, c) in ((float, float, int)[])[(-0.38f, 0.5f, 0xF078A8), (0.4f, -0.1f, 0x58D8E8), (-0.34f, -0.05f, 0xFF9848)])
        {
            m.Beam(Limb.Body, At(x, 1.08f, z), At(x * 1.2f, 1.34f, z), 0.07f, 0.07f, Shine(c));
            m.Beam(Limb.Body, At(x, 1.18f, z), At(x * 0.8f, 1.3f, z + 0.1f), 0.05f, 0.05f, Shine(c));
        }
        // Les yeux sur leurs tiges, les pinces, les pattes.
        Pivot(m, At(0, 0.5f, -0.48f), Limb.Head);
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Head, At(side * 0.13f, 0.52f, -0.48f), At(side * 0.18f, 0.82f, -0.58f), 0.06f, 0.06f, _ => Dark);
            m.Box(Limb.Head, At(side * 0.18f, 0.87f, -0.59f), At(0.12f, 0.11f, 0.11f), px => px.Face == Face.Near && px.X == 0 && px.Y == px.Rows - 1 ? new Paint(0xFFFFFF, true) : (Paint)0x140C18);
            var arm = side < 0 ? Limb.ArmL : Limb.ArmR;
            Pivot(m, At(side * 0.3f, 0.4f, -0.4f), arm);
            m.Beam(arm, At(side * 0.3f, 0.4f, -0.4f), At(side * 0.5f, 0.34f, -0.66f), 0.14f, 0.14f, shell);
            m.Box(arm, At(side * 0.5f, 0.34f, -0.82f), At(0.26f, side < 0 ? 0.3f : 0.2f, 0.28f), shell);
            m.Box(arm, At(side * 0.45f, 0.42f, -1.0f), At(0.09f, 0.09f, 0.18f), _ => Pale);
            m.Box(arm, At(side * 0.56f, 0.26f, -1.0f), At(0.09f, 0.08f, 0.16f), _ => Dark);
        }
        foreach (var (limb, side, z) in ((Limb, float, float)[])[(Limb.LegFL, -1, -0.2f), (Limb.LegBL, -1, 0.14f), (Limb.LegFR, 1, -0.2f), (Limb.LegBR, 1, 0.14f)])
        {
            Pivot(m, At(side * 0.3f, 0.36f, z), limb);
            m.Beam(limb, At(side * 0.3f, 0.36f, z), At(side * 0.66f, 0.46f, z * 1.5f), 0.11f, 0.11f, shell);
            m.Beam(limb, At(side * 0.66f, 0.46f, z * 1.5f), At(side * 0.8f, 0, z * 1.9f), 0.08f, 0.08f, _ => Dark);
        }
        return new(Species.BernardCitadelle, "Bernard-citadelle", "Un bernard-l'ermite qui a choisi une tour pour coquille. Ses fenêtres restent allumées.", 0.6f, 1.5f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.24f,
        };
    }

    // ---------- Oursin-astre ----------

    private static CreatureModel OursinAstreModel()
    {
        const int Night = 0x2C1848, Violet = 0x6838A0, Rose = 0xF060C0, Gold = 0xFFD860, Tip = 0xFFC0F0;
        var m = new Model();
        var skin = Speckle(Night, Violet, Rose, 61, 14);
        Pivot(m, At(0, 0.55f, 0), Limb.Body);
        Ball(m, Limb.Body, At(0, 0.55f, 0), At(0.66f, 0.6f, 0.66f), skin);
        // Un œil-étoile au milieu, devant.
        m.Box(Limb.Body, At(0, 0.6f, -0.34f), At(0.22f, 0.22f, 0.03f), px =>
            Math.Abs(px.X - px.Columns / 2) + Math.Abs(px.Y - px.Rows / 2) <= 1 ? 0x100818 : new Paint(Gold, true));
        Limb[] groups = [Limb.ArmL, Limb.ArmR, Limb.WingL, Limb.WingR, Limb.Tail];
        Pivot(m, At(0, 0.55f, 0), groups);
        for (var i = 0; i < 46; i++)
        {
            // Des épines réparties sur la boule par la spirale d'or.
            var y = 1 - (i + 0.5f) / 46 * 2;
            var r = MathF.Sqrt(1 - y * y);
            var a = i * 2.399963f;
            var d = At(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
            if (d.Z < -0.75f && MathF.Abs(d.Y) < 0.4f || d.Y < -0.85f) continue;
            var length = i % 3 == 0 ? 0.72f : 0.55f;
            var limb = groups[i % groups.Length];
            m.Beam(limb, At(0, 0.55f, 0) + d * 0.26f, At(0, 0.55f, 0) + d * length, 0.055f, 0.055f, px => px.Along > 0.72f ? new Paint(Tip, true) : (Paint)Violet);
        }
        m.Scale(1.15f);
        return new(Species.OursinAstre, "Oursin-astre", "Une étoile d'épines. Il les darde sur qui passe trop près.", 0.4f, 1.0f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.12f,
            Moves = (limb, anim, t) => limb == Limb.Body ? default(LimbPose)
                : anim == Anim.Curieux ? new LimbPose(Snap(t * 6 + (int)limb) * 0.22f, 0, Sn(t * 20 + (int)limb) * 0.05f)
                : new LimbPose(Sn(t * 1.6f + (int)limb * 1.3f) * 0.07f, Sn(t * 1.1f + (int)limb) * 0.07f),
        };
    }

    // ---------- Calmar d'encre ----------

    private static CreatureModel CalmarEncreModel()
    {
        const int Wine = 0x7A1C48, Deep = 0x3E0C30, Rose = 0xD84878, Glow = 0x70F0FF, Amber = 0xFFC040;
        var m = new Model();
        var skin = Speckle(Wine, Deep, Glow, 71, 46);
        Pivot(m, At(0, 0.9f, 0), Limb.Body);
        m.Box(Limb.Body, At(0, 0.9f, 0.3f), At(0.58f, 0.52f, 0.9f), skin);
        m.Box(Limb.Body, At(0, 0.9f, 0.92f), At(0.4f, 0.38f, 0.4f), skin);
        m.Box(Limb.Body, At(0, 0.9f, 1.24f), At(0.22f, 0.2f, 0.28f), skin);
        foreach (var side in (float[])[-1, 1])
        {
            var fin = side < 0 ? Limb.WingL : Limb.WingR;
            Pivot(m, At(side * 0.28f, 0.9f, 0.9f), fin);
            MerPlat(m, fin, 0.9f, [new(side * 0.2f, 0.5f), new(side * 0.78f, 1.05f), new(side * 0.2f, 1.42f)], (_, edge) => edge < 0.035f ? new Paint(Rose, true) : (Paint)Wine);
        }
        // La tête et ses grands yeux calmes.
        Pivot(m, At(0, 0.9f, -0.15f), Limb.Head);
        m.Box(Limb.Head, At(0, 0.86f, -0.34f), At(0.46f, 0.42f, 0.4f), skin);
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Head, At(side * 0.235f, 0.9f, -0.34f), At(0.025f, 0.2f, 0.22f), px =>
                px.X == px.Columns / 2 && px.Y > 0 && px.Y < px.Rows - 1 ? 0x10040C : new Paint(px.Y >= px.Rows - 2 ? 0xFFF0B0 : Amber, true));
        // Huit bras devant, dont deux plus longs à palette.
        Limb[] arms = [Limb.LegFL, Limb.LegFR, Limb.LegBL, Limb.LegBR, Limb.ArmL, Limb.ArmR];
        for (var i = 0; i < 8; i++)
        {
            var side = i % 2 == 0 ? -1f : 1f;
            var limb = i < 2 ? arms[4 + i] : arms[i % 4];
            var reach = i < 2 ? 1.25f : 0.72f;
            var root = At(side * (0.06f + i / 2 * 0.045f), 0.72f + i / 4 * 0.16f, -0.52f);
            if (!m.Pivots.ContainsKey(limb)) Pivot(m, root, limb);
            var mid = root + At(side * 0.14f, -0.1f, -reach * 0.55f);
            var end = mid + At(side * 0.1f, 0.06f - i % 3 * 0.07f, -reach * 0.45f);
            m.Beam(limb, root, mid, 0.09f, 0.09f, px => px.Face == Face.Bottom && px.X % 3 == 1 ? Rose : (Paint)Wine);
            m.Beam(limb, mid, end, 0.055f, 0.055f, px => px.Face == Face.Bottom && px.X % 3 == 1 ? Rose : (Paint)Deep);
            if (i < 2) m.Box(limb, end, At(0.13f, 0.07f, 0.2f), px => px.Face == Face.Top && px.X % 2 == 0 ? new Paint(Glow, true) : (Paint)Rose);
        }
        return new(Species.CalmarEncre, "Calmar d'encre", "Il surgit, souffle son encre noire et s'éclipse.", 1.4f, 4.6f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb switch
            {
                Limb.Body or Limb.Head => default(LimbPose),
                Limb.WingL => new LimbPose(0, 0, Sn(t * 4) * 0.35f),
                Limb.WingR => new LimbPose(0, 0, -Sn(t * 4) * 0.35f),
                _ when anim == Anim.Curieux => new LimbPose(Snap(t * 6) * 0.3f - 0.1f, Sn(t * 6) * 0.3f * ((int)limb % 2 == 0 ? 1 : -1)),
                _ => new LimbPose(Sn(t * 2.6f + (int)limb * 1.4f) * 0.14f, Sn(t * 1.8f + (int)limb) * 0.12f),
            },
            Bob = (_, t) => Sn(t * 1.6f) * 0.08f,
        };
    }

    // ---------- Anguille-foudre ----------

    private static CreatureModel AnguilleFoudreModel()
    {
        const int Ink = 0x141C34, Steel = 0x2C4470, Belly = 0xB8D8E8, Bolt = 0xFFF060, Spark = 0x90F8FF;
        var m = new Model();
        Func<Pixel, Paint> skin = px =>
        {
            if (px.Face == Face.Bottom) return Belly;
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 ? Steel : Ink;
            var zig = px.Rows / 2 + Math.Abs(px.X % 6 - 3) - 1;
            return px.Y == zig ? new Paint(Bolt, true) : px.Y < px.Rows / 3 ? Steel : Ink;
        };
        Func<Vector2, float, Paint> fin = (_, edge) => edge < 0.025f ? new Paint(Spark, true) : (Paint)Steel;
        Pivot(m, At(0, 0.6f, 0), Limb.Body);
        m.Box(Limb.Body, At(0, 0.6f, -0.2f), At(0.28f, 0.36f, 0.7f), skin);
        MerDebout(m, Limb.Body, 0, [new(-0.5f, 0.77f), new(-0.2f, 0.98f), new(0.15f, 0.77f)], fin);
        Pivot(m, At(0, 0.6f, -0.55f), Limb.Head);
        m.Box(Limb.Head, At(0, 0.6f, -0.74f), At(0.3f, 0.3f, 0.4f), skin);
        m.Box(Limb.Head, At(0, 0.56f, -1.02f), At(0.22f, 0.18f, 0.18f), skin);
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.155f, 0.66f, -0.84f), At(0.015f, 0.07f, 0.09f), px => px.X == 1 ? 0x08081C : new Paint(Spark, true));
            m.Beam(Limb.Head, At(side * 0.1f, 0.74f, -0.8f), At(side * 0.22f, 0.94f, -0.62f), 0.035f, 0.035f, px => px.Along > 0.7f ? new Paint(Spark, true) : (Paint)Steel);
        }
        // Le long corps en quatre tronçons qui ondulent.
        Limb[] chain = [Limb.Tail, Limb.Tail2, Limb.Tail3, Limb.Tail4];
        for (var i = 0; i < 4; i++)
        {
            var z = 0.14f + i * 0.42f;
            var size = 1 - i * 0.18f;
            Pivot(m, At(0, 0.6f, z), chain[i]);
            m.Box(chain[i], At(0, 0.6f, z + 0.21f), At(0.26f * size, 0.34f * size, 0.46f), skin);
            MerDebout(m, chain[i], 0, [new(z, 0.6f + 0.17f * size), new(z + 0.24f, 0.6f + 0.34f * size), new(z + 0.42f, 0.6f + 0.15f * size)], fin);
        }
        MerDebout(m, Limb.Tail4, 0, [new(1.72f, 0.6f), new(2.1f, 0.84f), new(1.94f, 0.6f), new(2.1f, 0.38f)], fin);
        return new(Species.AnguilleFoudre, "Anguille-foudre", "Elle charge en crépitant : garde tes distances.", 1.3f, 5.4f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) =>
            {
                var speed = anim is Anim.Fuite or Anim.Curieux ? 9 : 3.6f;
                return limb switch
                {
                    Limb.Body => default(LimbPose),
                    Limb.Head => new LimbPose(anim == Anim.Curieux ? Snap(t * 6) * 0.25f : 0, Sn(t * speed + 1) * 0.1f),
                    >= Limb.Tail2 => new LimbPose(0, Sn(t * speed - ((int)limb - (int)Limb.Tail2 + 1) * 1.1f) * 0.3f),
                    _ => new LimbPose(0, Sn(t * speed) * 0.25f),
                };
            },
            Bob = (_, t) => Sn(t * 1.5f) * 0.05f,
        };
    }

    // ---------- Scaphandrier ----------

    private static CreatureModel ScaphandrierModel()
    {
        const int Brass = 0xC89040, Dark = 0x7A5420, Suit = 0x3C4C50, Fold = 0x28343A, Rust = 0x8A4A2C, Weed = 0x3A7A48, Barnacle = 0xD8D0C0, Glow = 0x78F8B8;
        var m = new Model();
        Func<Pixel, Paint> brass = px =>
            Pelt.Grain(px.X / 2 + (int)px.Face * 13, px.Y / 2, 81, 7) == 0 ? Rust
            : px.X == 0 || px.Y == 0 || px.X == px.Columns - 1 || px.Y == px.Rows - 1 ? Dark
            : Pelt.Grain(px.X + (int)px.Face * 29, px.Y, 82, 23) == 0 ? Barnacle : Brass;
        var suit = Speckle(Suit, Fold, Weed, 83, 90);
        Pivot(m, At(0, 1.2f, 0), Limb.Body);
        m.Box(Limb.Body, At(0, 1.18f, 0), At(0.74f, 0.66f, 0.46f), suit);
        m.Box(Limb.Body, At(0, 1.48f, 0), At(0.86f, 0.18f, 0.56f), brass);
        m.Box(Limb.Body, At(0, 0.86f, 0), At(0.66f, 0.12f, 0.5f), brass);
        // Les réservoirs dans le dos et leurs tuyaux.
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Body, At(side * 0.17f, 1.22f, 0.36f), At(0.24f, 0.62f, 0.24f), brass);
            m.Beam(Limb.Body, At(side * 0.17f, 1.5f, 0.38f), At(side * 0.2f, 1.82f, 0.2f), 0.07f, 0.07f, _ => Fold);
            // Des algues pendent de ses épaules.
            MerDebout(m, Limb.Body, side * 0.44f, [new(-0.1f, 1.45f), new(0.14f, 1.45f), new(0.1f, 0.96f), new(0, 1.14f), new(-0.08f, 0.88f)], (_, _) => (Paint)Weed);
        }
        // Le casque rond : aucun visage, seulement une lueur derrière le hublot.
        Pivot(m, At(0, 1.56f, 0), Limb.Head);
        Ball(m, Limb.Head, At(0, 1.85f, 0), At(0.64f, 0.6f, 0.62f), brass);
        m.Box(Limb.Head, At(0, 1.85f, -0.315f), At(0.34f, 0.32f, 0.05f), px =>
        {
            float dx = px.X - (px.Columns - 1) / 2f, dy = px.Y - (px.Rows - 1) / 2f;
            var d = MathF.Sqrt(dx * dx + dy * dy);
            return d > 4.4f ? Dark : Math.Abs(dx) < 0.6f || Math.Abs(dy) < 0.6f ? Brass : new Paint(d < 2.6f ? Glow : 0x2A8A70, true);
        });
        m.Box(Limb.Head, At(0, 2.18f, 0), At(0.16f, 0.09f, 0.16f), _ => Dark);
        foreach (var side in (float[])[-1, 1])
        {
            var arm = side < 0 ? Limb.ArmL : Limb.ArmR;
            Pivot(m, At(side * 0.46f, 1.42f, 0), arm);
            m.Beam(arm, At(side * 0.46f, 1.42f, 0), At(side * 0.56f, 0.98f, -0.04f), 0.24f, 0.24f, suit);
            m.Beam(arm, At(side * 0.56f, 0.98f, -0.04f), At(side * 0.6f, 0.68f, -0.14f), 0.2f, 0.2f, suit);
            m.Box(arm, At(side * 0.61f, 0.62f, -0.16f), At(0.26f, 0.2f, 0.26f), brass);
            var leg = side < 0 ? Limb.LegFL : Limb.LegFR;
            Pivot(m, At(side * 0.2f, 0.84f, 0), leg);
            m.Box(leg, At(side * 0.2f, 0.52f, 0), At(0.28f, 0.66f, 0.3f), suit);
            m.Box(leg, At(side * 0.2f, 0.11f, -0.05f), At(0.34f, 0.22f, 0.46f), brass);
        }
        // Une vieille ancre au bout du bras droit.
        m.Beam(Limb.ArmR, At(0.62f, 0.62f, -0.3f), At(0.62f, 1.36f, -0.34f), 0.07f, 0.07f, _ => Fold);
        m.Beam(Limb.ArmR, At(0.62f, 0.62f, -0.3f), At(0.62f, 0.18f, -0.3f), 0.09f, 0.09f, brass);
        foreach (var way in (float[])[-1, 1])
            m.Beam(Limb.ArmR, At(0.62f, 0.2f, -0.3f), At(0.62f, 0.46f, -0.3f + way * 0.34f), 0.08f, 0.08f, brass);
        return new(Species.Scaphandrier, "Scaphandre errant", "Un vieux scaphandre qui garde les épaves. Personne ne sait qui marche dedans.", 0.8f, 2.0f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.1f,
            Moves = (limb, anim, t) =>
                anim == Anim.Curieux && limb == Limb.ArmR ? new LimbPose(Snap(t * 4) * 2.2f - MathF.Max(0, -Sn(t * 4)) * 0.4f, 0)
                : anim == Anim.Curieux && limb == Limb.ArmL ? new LimbPose(0.6f, 0)
                : limb == Limb.Head ? new LimbPose(0, Sn(t * 0.6f) * 0.3f) : null,
        };
    }

    // ---------- Ver des cheminées ----------

    private static CreatureModel VerCheminéeModel()
    {
        const int Tube = 0xD8C8B0, Ring = 0x8A7864, Red = 0xD82838, Deep = 0x8A0C28, Flame = 0xFF9038, Rock = 0x2C2830;
        var m = new Model();
        Pivot(m, At(0, 0.1f, 0), Limb.Body);
        m.Box(Limb.Body, At(0, 0.12f, 0), At(0.86f, 0.24f, 0.86f), Speckle(Rock, 0x1C1820, Flame, 91, 30));
        Func<Pixel, Paint> tube = px => px.Face is Face.Top or Face.Bottom ? Ring : px.Y % 6 == 0 ? Ring : Pelt.Grain(px.X, px.Y, 92, 9) == 0 ? 0xB8A890 : Tube;
        m.Box(Limb.Body, At(0, 0.66f, 0), At(0.46f, 0.9f, 0.46f), tube);
        m.Box(Limb.Body, At(0, 1.12f, 0), At(0.54f, 0.1f, 0.54f), _ => Ring);
        foreach (var (x, z, h) in ((float, float, float)[])[(-0.34f, 0.2f, 0.6f), (0.33f, 0.26f, 0.45f), (0.3f, -0.26f, 0.3f)])
        {
            m.Box(Limb.Body, At(x, h / 2 + 0.2f, z), At(0.16f, h, 0.16f), tube);
            m.Box(Limb.Body, At(x, h + 0.24f, z), At(0.2f, 0.09f, 0.2f), _ => Red);
        }
        // Le panache rouge sort du tube et se balance.
        Pivot(m, At(0, 1.12f, 0), Limb.Head);
        m.Box(Limb.Head, At(0, 1.3f, 0), At(0.28f, 0.36f, 0.28f), Speckle(Red, Deep, Flame, 93, 14));
        for (var i = 0; i < 11; i++)
        {
            var a = i * MathF.Tau / 11;
            var spread = i % 2 == 0 ? 0.42f : 0.28f;
            m.Beam(Limb.Head, At(MathF.Cos(a) * 0.08f, 1.45f, MathF.Sin(a) * 0.08f), At(MathF.Cos(a) * spread, 1.86f + i % 3 * 0.09f, MathF.Sin(a) * spread), 0.06f, 0.06f,
                px => px.Along > 0.8f ? new Paint(Flame, true) : (Paint)(px.Y % 2 == 0 ? Red : Deep));
        }
        m.Box(Limb.Head, At(0, 1.52f, -0.15f), At(0.12f, 0.09f, 0.04f), Shine(0xFFE080));
        m.Scale(1.15f);
        return new(Species.VerCheminee, "Ver des cheminées", "Enraciné près des bouches chaudes, il crache des bouillons brûlants.", 0, 0, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = 0,
            Moves = (limb, anim, t) => limb != Limb.Head ? default(LimbPose)
                : anim == Anim.Curieux ? new LimbPose(-Snap(t * 6) * 0.45f + 0.08f, 0, Sn(t * 12) * 0.05f)
                : new LimbPose(Sn(t * 1.3f) * 0.12f, 0, Sn(t * 1.7f) * 0.12f),
            Bob = (_, _) => 0,
        };
    }

    // ---------- Baudroie-lanterne ----------

    private static CreatureModel BaudroieLanterneModel()
    {
        const int Ink = 0x1C1430, Plum = 0x342050, Lip = 0x684080, Glow = 0x70FFE0, Lure = 0xFFF0A0, Amber = 0xFFB040;
        var m = new Model();
        var skin = Speckle(Ink, Plum, Glow, 101, 38);
        Pivot(m, At(0, 0.85f, 0), Limb.Body);
        Ball(m, Limb.Body, At(0, 0.85f, 0.05f), At(1.05f, 0.95f, 1.15f), skin);
        // La grosse lèvre du haut, sur une bouche sans dents où couve une lueur.
        m.Box(Limb.Body, At(0, 0.78f, -0.54f), At(0.66f, 0.12f, 0.2f), _ => Lip);
        m.Box(Limb.Body, At(0, 0.67f, -0.52f), At(0.56f, 0.12f, 0.06f), px => new Paint(px.Y == 0 ? Amber : 0x803018, true));
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Body, At(side * 0.36f, 1.1f, -0.48f), At(0.18f, 0.18f, 0.08f), px => px.X == px.Columns / 2 && px.Y == px.Rows / 2 ? 0x080410 : new Paint(Lure, true));
            var fin = side < 0 ? Limb.WingL : Limb.WingR;
            Pivot(m, At(side * 0.5f, 0.75f, 0.1f), fin);
            MerPlat(m, fin, 0.72f, [new(side * 0.46f, -0.1f), new(side * 0.95f, 0.25f), new(side * 0.8f, 0.5f), new(side * 0.46f, 0.36f)],
                (_, edge) => edge < 0.035f ? new Paint(Glow, true) : (Paint)Plum);
        }
        // La mâchoire du bas, qui claque.
        Pivot(m, At(0, 0.62f, -0.1f), Limb.ArmL);
        m.Box(Limb.ArmL, At(0, 0.5f, -0.4f), At(0.74f, 0.2f, 0.5f), skin);
        m.Box(Limb.ArmL, At(0, 0.6f, -0.64f), At(0.68f, 0.08f, 0.08f), _ => Lip);
        // La canne et sa lanterne, loin devant.
        Pivot(m, At(0, 1.3f, -0.15f), Limb.Head);
        m.Beam(Limb.Head, At(0, 1.28f, -0.15f), At(0, 1.85f, -0.45f), 0.06f, 0.06f, _ => Lip);
        m.Beam(Limb.Head, At(0, 1.85f, -0.45f), At(0, 1.7f, -0.92f), 0.045f, 0.045f, _ => Lip);
        m.Box(Limb.Head, At(0, 1.56f, -0.95f), At(0.24f, 0.26f, 0.24f), Speckle(Lure, Amber, 0xFFFFFF, 102, 6));
        m.Box(Limb.Head, At(0, 1.56f, -0.95f), At(0.1f, 0.1f, 0.3f), Shine(0xFFFFE8));
        foreach (var (x, z) in ((float, float)[])[(-0.08f, -0.9f), (0.07f, -1.02f), (0, -0.86f)])
            m.Beam(Limb.Head, At(x, 1.44f, z), At(x * 2, 1.22f, z), 0.025f, 0.025f, Shine(Amber));
        Pivot(m, At(0, 0.85f, 0.6f), Limb.Tail);
        m.Box(Limb.Tail, At(0, 0.85f, 0.72f), At(0.3f, 0.34f, 0.34f), skin);
        MerDebout(m, Limb.Tail, 0, [new(0.84f, 0.85f), new(1.28f, 1.26f), new(1.14f, 0.85f), new(1.28f, 0.46f)], (_, edge) => edge < 0.04f ? new Paint(Glow, true) : (Paint)Plum);
        MerDebout(m, Limb.Body, 0, [new(-0.05f, 1.28f), new(0.2f, 1.58f), new(0.3f, 1.34f), new(0.52f, 1.46f), new(0.56f, 1.2f)], (_, edge) => edge < 0.03f ? new Paint(Glow, true) : (Paint)Plum);
        return new(Species.BaudroieLanterne, "Baudroie-lanterne", "Une belle lumière dans le noir. Derrière, il y a quelqu'un d'affamé.", 0.5f, 4.2f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb switch
            {
                Limb.Body => default(LimbPose),
                Limb.Head => new LimbPose(Sn(t * 1.7f) * 0.09f, Sn(t * 0.9f) * 0.16f),
                Limb.ArmL => new LimbPose(anim == Anim.Curieux ? -0.55f * (1 - Snap(t * 6)) : -0.04f - Sn(t * 1.2f) * 0.03f, 0),
                Limb.Tail => new LimbPose(0, Sn(t * (anim == Anim.Curieux ? 8 : 2.4f)) * 0.35f),
                _ => new LimbPose(0, 0, Sn(t * 3) * 0.3f * (limb == Limb.WingL ? 1 : -1)),
            },
            Bob = (_, t) => Sn(t * 1.1f) * 0.07f,
        };
    }

    // ---------- Chapelet des gouffres ----------

    private static CreatureModel ChapeletGouffresModel()
    {
        const int Deep = 0x301060, Violet = 0x6030A8, Rose = 0xFF70C0, Blue = 0x60C8FF, Gold = 0xFFE070;
        var m = new Model { Dot = 1 / 16f };
        Limb[] chain = [Limb.Body, Limb.Head, Limb.Tail, Limb.Tail2, Limb.Tail3, Limb.Tail4];
        // Six cloches enfilées, de plus en plus petites, chacune d'une autre lueur.
        for (var i = 0; i < chain.Length; i++)
        {
            var y = 3.5f - i * 0.58f;
            var size = 0.72f - i * 0.07f;
            var light = (i % 3) switch { 0 => Rose, 1 => Blue, _ => Gold };
            var limb = chain[i];
            var x = MathF.Sin(i * 1.3f) * 0.12f;
            Pivot(m, At(x, y + 0.25f, 0), limb);
            m.Box(limb, At(x, y, 0), At(size, 0.24f, size), px => px.Face == Face.Bottom ? new Paint(light, true) : px.X % 4 == 0 ? new Paint(light, true) : (Paint)(px.Y == 0 ? Violet : Deep));
            m.Box(limb, At(x, y + 0.17f, 0), At(size * 0.62f, 0.12f, size * 0.62f), Speckle(Violet, Deep, light, 111 + i, 10));
            m.Box(limb, At(x, y - 0.2f, 0), At(0.09f, 0.18f, 0.09f), Shine(light));
            // Des filaments urticants de chaque côté.
            foreach (var side in (float[])[-1, 1])
            {
                var root = At(x + side * size * 0.44f, y - 0.1f, side * 0.1f);
                var end = root + At(side * (0.2f + i % 2 * 0.12f), -0.7f - i % 3 * 0.18f, side * 0.06f);
                m.Beam(limb, root, end, 0.028f, 0.028f, px => px.Y % 4 == 0 ? new Paint(light, true) : (Paint)Violet);
                m.Box(limb, end, At(0.07f, 0.07f, 0.07f), Shine(light));
            }
        }
        return new(Species.ChapeletGouffres, "Chapelet des gouffres", "Un collier de cloches qui dérive. Ses filaments brûlent longtemps.", 0.45f, 1.1f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb == Limb.Body ? default(LimbPose)
                : anim == Anim.Curieux ? new LimbPose(Snap(t * 6 - (int)limb * 0.5f) * 0.5f, 0, Sn(t * 14 - (int)limb) * 0.25f)
                : new LimbPose(Sn(t * 1.4f - (int)limb) * 0.12f, 0, Sn(t * 1.1f - (int)limb * 1.4f) * 0.18f),
            Bob = (_, t) => Sn(t * 0.9f) * 0.2f,
        };
    }

    // ---------- Raie-constellation ----------

    private static CreatureModel RaieConstellationModel()
    {
        const int Night = 0x101838, Indigo = 0x24306C, Star = 0xE8F4FF, Cyan = 0x60E8F0, Belly = 0x8090C8;
        var m = new Model { Dot = 1 / 16f };
        var back = Speckle(Night, Indigo, Star, 121, 26);
        Pivot(m, At(0, 0.6f, 0), Limb.Body);
        m.Box(Limb.Body, At(0, 0.6f, 0), At(0.62f, 0.22f, 1.3f), px => px.Face == Face.Bottom ? Belly : back(px));
        foreach (var side in (float[])[-1, 1])
        {
            var wing = side < 0 ? Limb.WingL : Limb.WingR;
            Pivot(m, At(side * 0.3f, 0.6f, 0), wing);
            MerPlat(m, wing, 0.6f, [new(side * 0.28f, -0.55f), new(side * 1.2f, -0.18f), new(side * 1.85f, 0.42f), new(side * 1.05f, 0.34f), new(side * 0.28f, 0.6f)], (p, edge) =>
                edge < 0.045f ? new Paint(Cyan, true)
                : Pelt.Grain((int)(p.X * 16), (int)(p.Y * 16), 122, 34) == 0 ? new Paint(Star, true)
                : (Paint)(MathF.Abs(p.X) > 1 ? Indigo : Night));
            // Les deux cornes de tête, et un œil de chaque côté.
            m.Beam(Limb.Body, At(side * 0.22f, 0.6f, -0.62f), At(side * 0.3f, 0.56f, -0.98f), 0.12f, 0.07f, px => px.Along > 0.7f ? new Paint(Cyan, true) : (Paint)Indigo);
            m.Box(Limb.Body, At(side * 0.315f, 0.65f, -0.5f), At(0.02f, 0.08f, 0.1f), Shine(0xFFF0A0));
        }
        Pivot(m, At(0, 0.6f, 0.65f), Limb.Tail);
        m.Beam(Limb.Tail, At(0, 0.6f, 0.62f), At(0, 0.6f, 1.5f), 0.1f, 0.08f, px => (Paint)Indigo);
        Pivot(m, At(0, 0.6f, 1.5f), Limb.Tail2);
        m.Beam(Limb.Tail2, At(0, 0.6f, 1.48f), At(0, 0.6f, 2.3f), 0.05f, 0.04f, _ => Night);
        m.Box(Limb.Tail2, At(0, 0.6f, 2.34f), At(0.12f, 0.12f, 0.12f), Shine(Cyan));
        m.Scale(1.2f);
        return new(Species.RaieConstellation, "Raie-constellation", "Elle porte un ciel étoilé sur le dos et vole au ralenti au fond de la mer.", 1.1f, 3.2f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb switch
            {
                Limb.Body => default(LimbPose),
                Limb.WingL => new LimbPose(0, 0, Sn(t * 1.8f) * 0.34f),
                Limb.WingR => new LimbPose(0, 0, -Sn(t * 1.8f) * 0.34f),
                _ => new LimbPose(Sn(t * 1.8f - (int)limb) * 0.08f, Sn(t * 1.1f) * 0.12f),
            },
            Bob = (_, t) => Sn(t * 1.8f + 1.5f) * 0.1f,
        };
    }

    // ---------- Lampyre des fonds ----------

    private static CreatureModel LampyreModel()
    {
        const int Back = 0x183858, Silver = 0x78A8C8, Glow = 0x90FFF0, Gold = 0xFFE880;
        var m = new Model();
        Func<Pixel, Paint> skin = px =>
            px.Face is Face.Left or Face.Right && px.Y == 1 && px.X % 3 == 1 ? new Paint(Glow, true)
            : px.Face == Face.Top || px.Y >= px.Rows - 2 && px.Face != Face.Bottom ? Back : Silver;
        Pivot(m, At(0, 0.3f, 0), Limb.Body);
        m.Box(Limb.Body, At(0, 0.3f, -0.05f), At(0.14f, 0.22f, 0.36f), skin);
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Body, At(side * 0.075f, 0.34f, -0.17f), At(0.012f, 0.08f, 0.08f), px => px.X == 1 && px.Y == 0 ? new Paint(0x081018, false) : new Paint(Gold, true));
        m.Box(Limb.Body, At(0, 0.2f, -0.2f), At(0.08f, 0.05f, 0.08f), Shine(Gold));
        Pivot(m, At(0, 0.3f, 0.13f), Limb.Tail);
        m.Box(Limb.Tail, At(0, 0.3f, 0.19f), At(0.08f, 0.13f, 0.14f), skin);
        MerDebout(m, Limb.Tail, 0, [new(0.24f, 0.3f), new(0.4f, 0.44f), new(0.35f, 0.3f), new(0.4f, 0.16f)], (_, edge) => edge < 0.02f ? new Paint(Glow, true) : (Paint)Back);
        MerDebout(m, Limb.Body, 0, [new(-0.1f, 0.4f), new(0.04f, 0.5f), new(0.1f, 0.4f)], (_, _) => new Paint(Glow, true));
        return new(Species.Lampyre, "Lampyre des fonds", "Petits poissons-lanternes qui vont en bancs et s'éparpillent d'un éclair.", 1.2f, 3.8f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, t) => limb == Limb.Tail ? new LimbPose(0, Sn(t * (anim == Anim.Fuite ? 18 : 8)) * 0.4f) : default(LimbPose),
            Bob = (_, t) => Sn(t * 2.3f) * 0.05f,
        };
    }
}
