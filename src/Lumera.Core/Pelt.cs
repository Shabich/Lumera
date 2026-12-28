using System.Numerics;

namespace Lumera.Core;

/// <summary>La peau d'un dragon : ses couleurs, et la façon de les poser en écailles et en plaques.</summary>
internal sealed record Pelt(int Main, int Light, int Dark, int Night, int Belly, int Cream, int Seam, int Stripe, int Spot, int Gold)
{
    /// <summary>Les lucioles des flancs ; une peau de pierre n'en a pas.</summary>
    public bool Glows { get; init; } = true;

    public static int Grain(int x, int y, int salt, int of) => (int)(Noise.Hash(120 + salt, x, y, 0) % (uint)of);

    /// <summary>Des écailles imbriquées : une lèvre claire, une ombre dessous, une rangée sur deux décalée.</summary>
    public static int Scales(int x, int y, int main, int light, int shade)
    {
        var row = y / 2;
        var at = (x + row % 2 * 2) % 4;
        if (y % 2 == 1) return at is 1 or 2 ? light : main;
        return at == 0 ? shade : Grain(x / 4, row, 1, 6) == 0 ? shade : main;
    }

    /// <summary>Un mélange de deux couleurs : 0 donne la première, 1 la seconde.</summary>
    public static int Mix(int a, int b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        int C(int shift) => (int)float.Lerp((a >> shift) & 255, (b >> shift) & 255, t) << shift;
        return C(16) | C(8) | C(0);
    }

    public static int Tone(int rgb, float by) =>
        Math.Min(255, (int)((rgb >> 16 & 255) * by)) << 16 | Math.Min(255, (int)((rgb >> 8 & 255) * by)) << 8 | Math.Min(255, (int)((rgb & 255) * by));

    public static Func<Pixel, Paint> Solid(int main, int shade, int salt = 0) =>
        px => Grain(px.X, px.Y + (int)px.Face * 17, salt, 5) == 0 ? shade : main;

    /// <summary>La peau du corps, du cou et de la queue : dos sombre, flancs, ventre en plaques, lucioles.</summary>
    public Func<Pixel, Paint> Hide(int salt, bool lights = true) => px =>
    {
        switch (px.Face)
        {
            case Face.Bottom:
                return px.X % 3 == 2 ? Seam : px.X % 3 == 0 ? Cream : Belly;
            case Face.Top:
                var middle = Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1;
                if (middle) return px.X % 3 == 0 ? Stripe : Night;
                return Scales(px.X, px.Y, Dark, Main, Night);
            case Face.Left or Face.Right:
                var low = (px.Y + 0.5f) / px.Rows;
                if (low < 0.16f) return px.X % 3 == 2 ? Seam : Belly;
                if (low < 0.3f) return (px.X + px.Y) % 2 == 0 ? Seam : Light;
                if (low > 0.82f) return Scales(px.X, px.Y, Dark, Main, Night);
                if (lights && Glows && px.Y == (int)(px.Rows * 0.56f) && (px.X + salt) % 4 == 1) return new(Spot, true);
                if (lights && Glows && px.Y == (int)(px.Rows * 0.56f) - 1 && (px.X + salt) % 4 == 3) return new(Gold, true);
                return Scales(px.X + salt, px.Y, Main, Light, Dark);
            default:
                return Scales(px.X, px.Y, Main, Light, Dark);
        }
    };

    /// <summary>Une patte : des écailles, sombres vers le bout, avec quelques points qui luisent.</summary>
    public Func<Pixel, Paint> Limbs(int salt) => px =>
        Glows && px.Face is Face.Left or Face.Right && px.Y == px.Rows / 2 && (px.X + salt) % 5 == 2 ? new Paint(Gold, true)
        : px.Along > 0.75f ? Scales(px.X, px.Y, Dark, Main, Night) : Scales(px.X + salt, px.Y, Main, Light, Dark);
}
