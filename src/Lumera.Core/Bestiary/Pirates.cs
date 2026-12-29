using System.Numerics;

namespace Lumera.Core;

/// <summary>Les Écumeurs, pirates du rêve : manteaux de nuit, voiles violettes en lambeaux, lames et lanternes.</summary>
public static partial class Creatures
{
    private static CreatureModel[] PirateBeasts() => [EcumeurModel(false), EcumeurModel(true)];

    private static CreatureModel EcumeurModel(bool captain)
    {
        const int Skin = 0xC9A894, Shade = 0xA88674, Coat = 0x241C3E, Fold = 0x191230, Light = 0x3A2E62, Sail = 0x5B3A92, SailDark = 0x3C2766,
            Teal = 0x38E8D0, Violet = 0x9B6CFF, Blue = 0x4AA8FF, Foam = 0xC8E4EE, Ink = 0x14101E, White = 0xEDEAF8,
            Leather = 0x4A3442, Sole = 0x2A1E2A, Brass = 0xC8A45C, BrassDark = 0x96763C, Steel = 0xB8C8E0;
        var m = new Model();
        var coat = Cloth(Coat, Fold, Light, 911);
        var sail = Cloth(Sail, SailDark, Violet, 913);
        var brass = Pelt.Solid(Brass, BrassDark, 915);

        // ---------- Le corps : long manteau croisé, large ceinture de voile ----------
        m.Pivots[Limb.Body] = At(0, 0.95f, 0);
        m.Box(Limb.Body, At(0, 0.68f, 0), At(0.4f, 0.22f, 0.27f), coat);
        m.Box(Limb.Body, At(0, 0.81f, 0), At(0.37f, 0.1f, 0.25f), sail);
        m.Box(Limb.Body, At(0, 1.05f, 0), At(0.39f, 0.42f, 0.23f), px =>
        {
            if (px.Face != Face.Near) return coat(px);
            var mid = Math.Abs(px.X - (px.Columns - 1) / 2f);
            // La chemise claire dans l'échancrure, et deux rangs de boutons.
            if (mid < (px.Y - px.Rows / 2f) * 0.5f) return White;
            return px.Y % 3 == 1 && mid is >= 2 and < 3 ? Brass : coat(px);
        });
        m.Beam(Limb.Body, At(-0.18f, 1.24f, -0.125f), At(0.17f, 0.84f, -0.14f), 0.055f, 0.03f, px => px.X % 4 == 0 ? Brass : Leather);
        // Les pans du manteau, fendus, et la cape taillée dans une vieille voile.
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Body, At(side * 0.13f, 0.72f, 0.11f), At(side * 0.19f, captain ? 0.24f : 0.36f, 0.19f), Vector3.UnitX, 0.2f,
                (t, s, edge) => edge < 0.018f ? Light : Coat);
        for (var i = -2; i <= 2; i++)
        {
            var top = At(i * 0.085f, 1.24f, 0.135f);
            var drop = (captain ? 0.78f : 0.56f) - (i & 1) * 0.14f;
            m.Flap(Limb.Body, top, top + At(i * 0.04f, -drop, 0.14f), Vector3.UnitX, 0.115f,
                (t, s, edge) => edge < 0.012f ? SailDark : t > 0.86f ? new Paint(i % 2 == 0 ? Teal : Violet, true) : (Paint)(i % 2 == 0 ? Sail : SailDark));
        }

        // ---------- La tête : un visage adulte, de petits yeux de face ----------
        m.Pivots[Limb.Head] = At(0, 1.3f, 0);
        m.Box(Limb.Head, At(0, 1.32f, 0), At(0.11f, 0.09f, 0.11f), _ => Shade);
        m.Box(Limb.Head, At(0, 1.49f, 0), At(0.3f, 0.3f, 0.28f), px =>
        {
            if (px.Face == Face.Bottom) return Shade;
            if (px.Face == Face.Top) return Ink;
            if (px.Face == Face.Far) return Ink;
            if (px.Face is Face.Left or Face.Right) return px.Y >= px.Rows - 3 ? Ink : Skin;
            var x = Math.Min(px.X, px.Columns - 1 - px.X);
            if (px.Y == 5 && x is 1 or 2) return x == 2 ? new Paint(Teal, true) : new Paint(White);
            if (px.Y == 6 && x is >= 1 and <= 3) return Ink;
            if (px.Y >= px.Rows - 2) return Ink;
            if (captain)
            {
                // Une barbe courte, couleur d'écume.
                if (px.Y <= 2 && !(px.Y == 2 && x >= px.Columns / 2 - 2)) return Foam;
                if (px.Y == 2) return Shade;
                if (px.Y == 3 && x >= 2) return Foam;
            }
            // L'Écumeur cache le bas de son visage sous un foulard.
            else if (px.Y <= 3) return (px.X + px.Y) % 4 == 0 ? Violet : Sail;
            if (px.Y is 3 or 4 && x == px.Columns / 2 - 1) return Shade;
            return Skin;
        });
        if (captain)
        {
            // Le grand chapeau à bords relevés, sa lune de laiton et sa plume lumineuse.
            m.Box(Limb.Head, At(0, 1.66f, 0), At(0.56f, 0.045f, 0.46f), px => px.Face == Face.Bottom ? SailDark : Fold);
            m.Box(Limb.Head, At(0, 1.74f, 0.01f), At(0.32f, 0.13f, 0.3f), px => px.Y < 2 && px.Face != Face.Top ? Brass : coat(px));
            foreach (var side in (float[])[-1, 1])
                m.Flap(Limb.Head, At(side * 0.27f, 1.66f, 0.03f), At(side * 0.37f, 1.83f, 0.03f), Vector3.UnitZ, 0.4f,
                    (t, s, edge) => edge < 0.022f ? Brass : Coat);
            m.Box(Limb.Head, At(0, 1.75f, -0.155f), At(0.09f, 0.09f, 0.02f), px => px.X >= 2 && px.Y >= 1 && px.Y < px.Rows - 1 ? Coat : new Paint(Brass));
            var quill = At(0.12f, 1.78f, 0.08f);
            m.Flap(Limb.Head, quill, quill + At(0.16f, 0.24f, 0.3f), Vector3.UnitY, 0.13f,
                (t, s, edge) => MathF.Abs(s) < 0.012f ? new Paint(Foam, true) : new Paint(t > 0.6f ? Teal : Blue, t > 0.6f));
        }
        else
        {
            // Un bandeau de voile noué sur la tête, les pans au vent.
            m.Box(Limb.Head, At(0, 1.645f, 0), At(0.32f, 0.09f, 0.3f), sail);
            m.Box(Limb.Head, At(0, 1.7f, 0.01f), At(0.24f, 0.04f, 0.23f), sail);
            foreach (var side in (float[])[-1, 1])
                m.Flap(Limb.Head, At(side * 0.04f, 1.62f, 0.15f), At(side * 0.14f, 1.34f, 0.31f), Vector3.UnitX, 0.08f,
                    (t, s, edge) => t > 0.8f ? new Paint(Teal, true) : (Paint)Sail);
            m.Box(Limb.Head, At(0.163f, 1.44f, -0.02f), At(0.025f, 0.07f, 0.07f), _ => new Paint(Brass));
        }

        Limbs(m, 0.62f, 1.2f, 0.25f, Cloth(Fold, Ink, Coat, 917), Leather, Sole, Brass, coat, Skin, captain ? Brass : Teal, !captain);
        var hand = At(0.25f * 1.19f, 1.2f - 0.535f, -0.015f);
        if (captain)
        {
            // Des épaulettes en coquillage.
            foreach (var side in (float[])[-1, 1])
                m.Box(side < 0 ? Limb.ArmL : Limb.ArmR, At(side * 0.265f, 1.26f, 0), At(0.18f, 0.07f, 0.2f), px => px.Face == Face.Top && px.X % 2 == 0 ? Foam : brass(px));
            // La pièce à lanterne : un long canon de laiton au bout duquel couve un éclat de rêve.
            m.Beam(Limb.ArmR, hand + At(0, 0.14f, 0.02f), hand + At(0, -0.04f, -0.03f), 0.1f, 0.1f, _ => Leather);
            m.Beam(Limb.ArmR, hand + At(0, 0.02f, -0.07f), hand + At(0, -0.42f, -0.07f), 0.085f, 0.085f, px => px.Y % 5 == 0 ? BrassDark : Brass);
            m.Box(Limb.ArmR, hand + At(0, -0.45f, -0.07f), At(0.14f, 0.05f, 0.14f), brass);
            m.Box(Limb.ArmR, hand + At(0, -0.51f, -0.07f), At(0.085f, 0.085f, 0.085f), px => new Paint(px.Face == Face.Bottom ? Foam : Violet, true));
        }
        else
        {
            // Le sabre : garde de laiton, lame courbe au fil turquoise.
            m.Beam(Limb.ArmR, hand + At(0, 0, 0.09f), hand + At(0, 0, -0.04f), 0.045f, 0.045f, _ => Leather);
            m.Box(Limb.ArmR, hand + At(0, 0, -0.06f), At(0.06f, 0.17f, 0.04f), brass);
            Vector3[] blade = [hand + At(0, 0, -0.07f), hand + At(0, -0.015f, -0.28f), hand + At(0, 0.02f, -0.46f), hand + At(0, 0.11f, -0.62f)];
            for (var i = 0; i < 3; i++)
            {
                var tall = 0.085f - i * 0.018f;
                m.Beam(Limb.ArmR, blade[i], blade[i + 1], 0.022f, tall, px => px.Face is Face.Left or Face.Right && px.Y == 0 ? new Paint(Teal, true) : (Paint)Steel);
            }
        }
        // Une lanterne de rêve pendue à la ceinture.
        m.Box(Limb.Body, At(-0.23f, 0.68f, -0.05f), At(0.09f, 0.11f, 0.09f), px =>
            px.Face is Face.Top or Face.Bottom || px.X == 0 || px.X == px.Columns - 1 ? Brass : new Paint(captain ? Violet : Blue, true));

        if (captain) m.Scale(1.3f);
        else m.Scale(1.05f);

        // En attaque, le bras armé se lève : le sabre taille, la pièce à lanterne vise et recule.
        LimbPose? Attack(Limb limb, Anim anim, float t)
        {
            if (anim != Anim.Curieux) return null;
            return limb switch
            {
                Limb.ArmR => captain ? new(1.5f + MathF.Max(0, MathF.Sin(t * 5)) * 0.2f, 0) : new(1.35f + MathF.Sin(t * 8) * 0.9f, 0),
                Limb.ArmL => captain ? new(0.25f, 0) : new(-0.35f - MathF.Sin(t * 8) * 0.25f, 0),
                Limb.Head => new(0, 0),
                _ => null,
            };
        }

        return captain
            ? new(Species.CapitaineEcumeur, "Capitaine écumeur", "Maître d'un navire aux voiles sombres. Sa pièce à lanterne frappe de loin.", 1.1f, 2.6f, m.Pivots)
                { Triangles = m.Tris, Moves = Attack, SleepLift = -0.7f }
            : new(Species.Ecumeur, "Écumeur", "Pirate du rêve : il aborde les navires et pille au sabre.", 1.4f, 3.4f, m.Pivots)
                { Triangles = m.Tris, Moves = Attack, SleepLift = -0.55f };
    }
}
