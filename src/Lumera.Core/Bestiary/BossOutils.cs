using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — les boss (non légendaires) et ce qui sert à les dessiner.</summary>
public static partial class Creatures
{
    private static CreatureModel[] BossBeasts() => [MountainGolemModel(), GuivreCavernesModel(), HarpieOrageModel(), LeviathanNuagesModel(), HydreRoseauxModel()];

    /// <summary>Des taches de 3×3 pixels : la base de toutes les matières des boss.</summary>
    private static int BossGrain(Pixel px, int salt, int of, int size = 3) =>
        Pelt.Grain((px.X + (int)px.Face * 29) / size, px.Y / size, salt, of);

    /// <summary>Une roche en bancs : des strates, des éclats, de la mousse sur le dessus et qui coule sur les côtés.</summary>
    private static Func<Pixel, Paint> BossRoc(int salt, int main, int light, int dark, int moss = -1, int rune = -1) => px =>
    {
        if (moss >= 0 && px.Face == Face.Top)
            return BossGrain(px, salt + 1, 5) switch { 0 => Pelt.Tone(moss, 1.22f), 1 => Pelt.Tone(moss, 0.8f), 2 when BossGrain(px, salt + 2, 3) == 0 => main, _ => moss };
        if (moss >= 0 && px.Face is not Face.Bottom && px.Y >= px.Rows - 1 - Pelt.Grain(px.X / 2 + (int)px.Face * 13, 0, salt, 4)) return moss;
        if (rune >= 0 && px.Face is not (Face.Top or Face.Bottom) && px.Rows > 14 && px.Columns > 12)
        {
            // Une veine brisée qui luit, au milieu de la face.
            var line = px.Rows / 2 + Math.Abs((px.X + salt * 3) % 12 - 6) / 2 - 2;
            if (px.Y == line && px.X > 2 && px.X < px.Columns - 3) return new Paint(rune, true);
        }
        // Les joints des bancs, décalés d'un bloc à l'autre.
        var band = (px.Y + Pelt.Grain(px.X / 7, 0, salt + 3, 2)) / 6;
        if ((px.Y + Pelt.Grain(px.X / 7, 0, salt + 3, 2)) % 6 == 0) return dark;
        var g = Pelt.Grain((px.X + band * 5) / 5 + (int)px.Face * 17, band, salt, 6);
        return g == 0 ? light : g == 1 ? Pelt.Mix(main, dark, 0.45f) : BossGrain(px, salt + 4, 11, 1) == 0 ? light : main;
    };

    /// <summary>Un rocher arrondi.</summary>
    private static void BossCaillou(Model m, Limb limb, float x, float y, float z, float sx, float sy, float sz, Func<Pixel, Paint> paint) =>
        Ball(m, limb, At(x, y, z), At(sx, sy, sz), paint);

    /// <summary>Un cristal : un fût qui luit et sa pointe claire.</summary>
    private static void BossCristal(Model m, Limb limb, Vector3 root, Vector3 way, float thick, int color)
    {
        var tip = root + way;
        m.Beam(limb, root, tip, thick, thick, px => new Paint(px.Face == Face.Left ? Pelt.Tone(color, 0.75f) : px.Face == Face.Top ? Pelt.Mix(color, 0xFFFFFF, 0.3f) : color, true));
        m.Beam(limb, tip - way * 0.04f, tip + way * 0.24f, thick * 0.55f, thick * 0.55f, _ => new Paint(Pelt.Mix(color, 0xFFFFFF, 0.6f), true));
    }

    /// <summary>Deux os (haut, bas) dont le bout vise un point donné de profil (z, y) ; le pied reste à plat.</summary>
    private static LimbPose BossPatte(int part, Vector2 root, Vector2 joint, Vector2 end, Vector2 target)
    {
        var (upper, lower) = Gait.Reach(root, joint, end, target);
        return new(part == 0 ? upper : part == 1 ? lower : -(upper + lower), 0);
    }

    /// <summary>Monte de 0 à 1 en douceur quand t va de « from » à « to ».</summary>
    private static float BossDoux(float t, float from, float to)
    {
        var u = Math.Clamp((t - from) / (to - from), 0, 1);
        return u * u * (3 - 2 * u);
    }

    /// <summary>Un coup : on arme lentement, on frappe d'un trait, on reste un instant. Renvoie 0 à 1.</summary>
    private static float BossCoup(float f, float rate)
    {
        var t = f * rate % 1;
        return t < 0.6f ? BossDoux(t, 0, 0.55f) : 1 - BossDoux(t, 0.62f, 0.72f);
    }
}
