namespace Lumera.Core;

/// <summary>Les Orunes, géants paisibles : peau de pierre, barbe de mousse, mains larges.</summary>
public static partial class Creatures
{
    private static CreatureModel Giant(int variant = 0)
    {
        var mason = variant == 0;
        var (Skin, Shade, Coat) = mason ? (0xA9A2B8, 0x857E96, 0x8A4E3A) : (0xB8A68E, 0x94836E, 0x3E6E50);
        int Fold = Pelt.Tone(Coat, 0.8f), Light = Pelt.Tone(Coat, 1.3f);
        const int Moss = 0x5E9A62, MossDark = 0x3E7048, Belt = 0xD8C090, BeltDark = 0xB09868, Dark = 0x3A3448, Ink = 0x14101E,
            Glow = 0x9FFFE0, Wood = 0x6E4A3A, Stone = 0x77728A;
        var m = new Model();
        var coat = Cloth(Coat, Fold, Light, 71);
        var belt = Pelt.Solid(Belt, BeltDark, 72);
        Func<Pixel, Paint> rock = px => Pelt.Grain(px.X / 2, px.Y / 2, 73 + (int)px.Face, 6) == 0 ? Shade : Skin;
        Func<Pixel, Paint> moss = px => Pelt.Grain(px.X, px.Y, 74, 3) == 0 ? MossDark : Moss;

        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Box(Limb.Body, At(0, 0.6f, 0), At(0.56f, 0.2f, 0.4f), coat);
        m.Box(Limb.Body, At(0, 0.73f, 0), At(0.54f, 0.09f, 0.38f), belt);
        // Un buste large et voûté.
        m.Box(Limb.Body, At(0, 0.98f, 0), At(0.66f, 0.42f, 0.42f), coat);
        m.Box(Limb.Body, At(0, 1.2f, 0.06f), At(0.72f, 0.14f, 0.4f), rock);
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Body, At(side * 0.29f, 1.31f, 0.06f), At(0.18f, 0.09f, 0.26f), moss);

        // La tête est petite pour le corps : un adulte, des yeux d'une ligne sous une arcade épaisse.
        m.Pivots[Limb.Head] = At(0, 1.25f, -0.04f);
        m.Box(Limb.Head, At(0, 1.41f, -0.08f), At(0.34f, 0.32f, 0.3f), px =>
        {
            if (px.Face != Face.Near) return rock(px);
            var x = Math.Min(px.X, px.Columns - 1 - px.X);
            if (px.Y == 5 && x is 2 or 3) return x == 3 ? new Paint(Ink) : new Paint(0xE8E4E8);
            return rock(px);
        });
        m.Box(Limb.Head, At(0, 1.485f, -0.235f), At(0.32f, 0.05f, 0.05f), _ => Shade);
        m.Box(Limb.Head, At(0, 1.39f, -0.245f), At(0.08f, 0.11f, 0.05f), _ => Skin);
        // La barbe de mousse, en mèches.
        m.Box(Limb.Head, At(0, 1.27f, -0.22f), At(0.28f, 0.09f, 0.08f), moss);
        m.Box(Limb.Head, At(0, 1.18f, -0.24f), At(0.2f, 0.11f, 0.06f), moss);
        m.Box(Limb.Head, At(0, 1.09f, -0.245f), At(0.1f, 0.09f, 0.05f), moss);
        if (mason)
        {
            m.Box(Limb.Head, At(0, 1.59f, -0.07f), At(0.38f, 0.07f, 0.34f), belt);
            m.Box(Limb.Head, At(0, 1.655f, -0.07f), At(0.28f, 0.07f, 0.26f), coat);
            // Le maillet de pierre, porté dans le dos.
            m.Beam(Limb.Body, At(-0.24f, 0.7f, 0.27f), At(0.22f, 1.34f, 0.3f), 0.06f, 0.06f, _ => Wood);
            m.Box(Limb.Body, At(0.25f, 1.4f, 0.3f), At(0.26f, 0.18f, 0.18f), px => px.X == 0 || px.Y == 0 ? Dark : Stone);
        }
        else
        {
            // De jeunes pousses lui ont pris sur la tête, et il porte une hotte de semis.
            foreach (var (x, z, h) in ((float, float, float)[])[(-0.1f, -0.1f, 0.14f), (0.08f, -0.02f, 0.2f), (0.01f, -0.16f, 0.1f)])
            {
                m.Beam(Limb.Head, At(x, 1.56f, z), At(x, 1.56f + h, z), 0.022f, 0.022f, _ => Moss);
                m.Box(Limb.Head, At(x, 1.58f + h, z), At(0.07f, 0.05f, 0.07f), _ => new Paint(x < 0 ? 0xF2A6E8 : Glow, true));
            }
            m.Box(Limb.Body, At(0, 0.98f, 0.33f), At(0.4f, 0.44f, 0.24f), px => px.Y % 4 == 0 || px.X % 5 == 0 ? Wood : Belt);
            m.Box(Limb.Body, At(0, 1.24f, 0.33f), At(0.34f, 0.1f, 0.2f), moss);
        }

        Limbs(m, 0.55f, 1.14f, 0.36f, Cloth(Dark, 0x2C2838, Coat, 75), Wood, Dark, Belt, px => px.Along > 0.6f ? Skin : coat(px), Skin, Glow, false);
        m.Scale(1.9f);
        return new(Species.Orune, "Orune", "Géant paisible des hautes vallées : " + (mason ? "maçon." : "jardinier."), 0.7f, 1.6f, m.Pivots) { Triangles = m.Tris };
    }
}
