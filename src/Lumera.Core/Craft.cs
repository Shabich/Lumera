using System.Numerics;

namespace Lumera.Core;

/// <summary>Ce qui sert à tous les animaux et aux peuples : pelages, yeux, oreilles et nageoires découpées.</summary>
internal static class Craft
{
    /// <summary>Un pelage en mèches : des reflets, des ombres, et le ventre clair.</summary>
    public static Func<Pixel, Paint> Fur(int main, int light, int dark, int belly, int salt, float line = 0.22f) => px =>
    {
        if (px.Face == Face.Bottom) return Pelt.Grain(px.X, px.Y, salt, 4) == 0 ? light : belly;
        if (px.Face is Face.Left or Face.Right && (px.Y + Pelt.Grain(px.X, 1, salt, 2)) < px.Rows * line) return belly;
        // Des mèches de trois pixels, décalées d'une colonne à l'autre.
        var strand = Pelt.Grain(px.X + (int)px.Face * 31, (px.Y + Pelt.Grain(px.X, 0, salt, 3)) / 3, salt, 8);
        return strand == 0 ? light : strand == 1 ? dark : main;
    };

    /// <summary>
    /// Un œil de deux pixels sur trois, cerné, avec sa pupille et son éclat. x, y : le coin bas ; le
    /// museau est du côté des grandes colonnes.
    /// </summary>
    public static Paint? Eye(Pixel px, int x, int y, int iris, int ring, bool glow = false, int wide = 2, int tall = 3)
    {
        int u = px.X - x, v = px.Y - y;
        if (px.Face is not (Face.Left or Face.Right) || u < -1 || u > wide || v < -1 || v > tall) return null;
        if (u == -1 || u == wide || v == -1 || v == tall) return (u is -1 || u == wide) && (v == -1 || v == tall) ? null : ring;
        if (u == wide - 1 && v == tall - 1) return new Paint(0xFFFFFF, true);
        return u == wide - 1 ? (Paint)0x14101E : new Paint(iris, glow);
    }

    /// <summary>
    /// Un regard doux, vu de face : un iris de deux pixels sur deux avec son éclat, un coin de blanc vers
    /// le nez et un cil fin. x compte depuis le bord de la tête (les deux yeux se répondent), y est le bas.
    /// </summary>
    public static Paint? Gaze(Pixel px, int x, int y, int iris, int lash, bool glow = true)
    {
        var u = Math.Min(px.X, px.Columns - 1 - px.X) - x;
        var v = px.Y - y;
        if (v == 2 && u is >= 0 and <= 1 || v == 1 && u == -1) return lash;
        if (v is not (0 or 1)) return null;
        return u switch
        {
            0 => v == 1 ? new Paint(0xFFFFFF, glow) : new Paint(iris, glow),
            1 => new Paint(v == 0 ? iris : Pelt.Tone(iris, 0.45f), glow),
            2 => (Paint)0xF4F0F8,
            _ => null,
        };
    }

    /// <summary>
    /// Une feuille de matière découpée (oreille, nageoire, mèche) : elle part de sa racine, s'élargit
    /// puis finit en pointe. La peinture reçoit l'avancée (0 à 1), l'écart à l'axe et la distance au bord.
    /// </summary>
    public static void Flap(this Model m, Limb limb, Vector3 root, Vector3 tip, Vector3 across, float width, Func<float, float, float, Paint> paint)
    {
        var along = tip - root;
        var length = along.Length();
        along /= length;
        across = Vector3.Normalize(across - along * Vector3.Dot(across, along));
        Vector2[] outline =
        [
            new(0, -width * 0.28f), new(length * 0.3f, -width * 0.5f), new(length * 0.66f, -width * 0.38f), new(length, 0),
            new(length * 0.66f, width * 0.38f), new(length * 0.3f, width * 0.5f), new(0, width * 0.28f),
        ];
        m.Sheet(limb, root, along, across, outline, (p, edge) => paint(p.X / length, p.Y, edge));
    }

    /// <summary>Une touffe aux pointes en dents de scie, pour les collerettes et les bouts de queue.</summary>
    public static void Tuft(this Model m, Limb limb, Vector3 root, Vector3 tip, Vector3 across, float width, int main, int light, bool glow = false)
    {
        var along = tip - root;
        var length = along.Length();
        along /= length;
        across = Vector3.Normalize(across - along * Vector3.Dot(across, along));
        Vector2[] outline =
        [
            new(0, -width * 0.3f), new(length * 0.55f, -width * 0.5f), new(length * 0.5f, -width * 0.24f), new(length * 0.95f, -width * 0.26f),
            new(length * 0.72f, -width * 0.04f), new(length, width * 0.12f), new(length * 0.64f, width * 0.2f), new(length * 0.8f, width * 0.46f),
            new(0, width * 0.3f),
        ];
        m.Sheet(limb, root, along, across, outline, (p, edge) => new(p.X > length * 0.55f || edge < 0.02f ? light : main, glow));
    }
}
