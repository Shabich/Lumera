using System.Numerics;

namespace Lumera.Core;

/// <summary>Les Aïrans, peuple du ciel : élancés, coiffés de plumes, drapés d'une cape d'ailes.</summary>
public static partial class Creatures
{
    private static CreatureModel SkyFolk(int variant = 0)
    {
        var mapper = variant == 0;
        var (Skin, Coat, Plume) = mapper ? (0xC8D8F0, 0x3A5AA8, 0x8CD8F8) : (0xE8C8B0, 0x6A3A88, 0xF2A6C8);
        int Shade = Pelt.Tone(Skin, 0.82f), Fold = Pelt.Tone(Coat, 0.8f), Light = Pelt.Tone(Coat, 1.35f), Deep = Pelt.Tone(Plume, 0.7f);
        const int Gold = 0xE8C878, GoldDark = 0xC0A058, Dark = 0x242A48, Ink = 0x14101E, White = 0xF4F6FF, Glow = 0x9FF4FF,
            Wood = 0x6E4A3A, Paper = 0xF0E4C0;
        var m = new Model();
        var coat = Cloth(Coat, Fold, Light, 81);
        var belt = Pelt.Solid(Gold, GoldDark, 82);

        m.Pivots[Limb.Body] = At(0, 0.95f, 0);
        m.Box(Limb.Body, At(0, 0.66f, 0), At(0.38f, 0.2f, 0.26f), coat);
        m.Box(Limb.Body, At(0, 0.79f, 0), At(0.33f, 0.07f, 0.23f), belt);
        m.Box(Limb.Body, At(0, 1.04f, 0), At(0.36f, 0.44f, 0.22f), px =>
            px.Face == Face.Near && Math.Abs(px.X - (px.Columns - 1) / 2f) < 1 ? Gold : coat(px));
        m.Box(Limb.Body, At(0, 1.26f, 0), At(0.44f, 0.07f, 0.26f), belt);
        // La cape de plumes, en trois rangs qui s'évasent.
        for (var row = 0; row < 3; row++)
        for (var i = -2; i <= 2; i++)
        {
            var top = At(i * (0.08f + row * 0.025f), 1.24f - row * 0.22f, 0.13f + row * 0.025f);
            m.Flap(Limb.Body, top, top + At(i * 0.03f, -0.36f, 0.05f), Vector3.UnitX, 0.14f,
                (t, s, edge) => edge < 0.016f ? Deep : t > 0.72f ? new Paint(White) : (Paint)(row % 2 == 0 ? Plume : Light));
        }

        m.Pivots[Limb.Head] = At(0, 1.3f, 0);
        m.Box(Limb.Head, At(0, 1.33f, 0), At(0.1f, 0.08f, 0.1f), _ => Shade);
        m.Box(Limb.Head, At(0, 1.5f, 0), At(0.3f, 0.3f, 0.28f), px =>
        {
            if (px.Face != Face.Near) return px.Face == Face.Bottom ? Shade : Skin;
            var x = Math.Min(px.X, px.Columns - 1 - px.X);
            // Des yeux d'une ligne, un nez, une bouche, et deux traits peints sur les joues.
            if (px.Y == 5 && x is 1 or 2) return x == 2 ? new Paint(Ink) : new Paint(White);
            if (px.Y is 3 or 4 && x == px.Columns / 2 - 1) return Shade;
            if (px.Y == 2 && x >= px.Columns / 2 - 2) return Pelt.Mix(Skin, 0xA04060, 0.5f);
            if (px.Y == 3 && x is 0 or 1) return Plume;
            return Skin;
        });
        // La crête de grandes plumes.
        for (var i = -2; i <= 2; i++)
        {
            var root = At(i * 0.055f, 1.63f, 0.02f);
            m.Flap(Limb.Head, root, root + At(i * 0.09f, 0.3f - i * i * 0.04f, 0.22f), Vector3.UnitX, 0.09f,
                (t, s, edge) => MathF.Abs(s) < 0.012f ? new Paint(Glow, true) : (Paint)(t > 0.65f ? White : i % 2 == 0 ? Plume : Deep));
        }
        m.Box(Limb.Head, At(0, 1.62f, 0), At(0.32f, 0.06f, 0.3f), belt);

        if (mapper)
        {
            // Des rouleaux de cartes dans un carquois, et une longue-vue à la ceinture.
            m.Beam(Limb.Body, At(-0.14f, 0.82f, 0.26f), At(0.14f, 1.32f, 0.28f), 0.14f, 0.14f, px => px.Y % 5 == 0 ? Gold : Wood);
            for (var i = 0; i < 3; i++)
                m.Beam(Limb.Body, At(0.1f + i * 0.04f, 1.27f, 0.25f + i * 0.02f), At(0.2f + i * 0.05f, 1.46f - i * 0.03f, 0.27f), 0.045f, 0.045f, _ => Paper);
            m.Beam(Limb.Body, At(0.21f, 0.82f, -0.05f), At(0.24f, 0.6f, -0.1f), 0.06f, 0.06f, px => px.Y % 4 == 0 ? Dark : Gold);
        }
        else
        {
            // Des lunettes de vol relevées sur le front, et une corde d'amarrage en bandoulière.
            foreach (var side in (float[])[-1, 1])
                m.Box(Limb.Head, At(side * 0.07f, 1.6f, -0.16f), At(0.1f, 0.07f, 0.04f), px =>
                    px.X == 0 || px.Y == 0 || px.X == px.Columns - 1 || px.Y == px.Rows - 1 ? Wood : new Paint(Glow, true));
            m.Beam(Limb.Body, At(0.17f, 1.24f, -0.13f), At(-0.18f, 0.78f, -0.14f), 0.05f, 0.03f, px => px.X % 3 == 0 ? Wood : 0xA88860);
        }

        Limbs(m, 0.62f, 1.2f, 0.25f, Cloth(Dark, 0x1C2038, Coat, 83), Wood, Dark, Gold, px => px.Along > 0.7f ? Gold : coat(px), Skin, Glow, false);
        m.Scale(1.08f);
        return new(Species.Airan, "Aïran", "Peuple du ciel : " + (mapper ? "cartographe." : "éleveur de montures."), 0.9f, 2.2f, m.Pivots) { Triangles = m.Tris };
    }
}
