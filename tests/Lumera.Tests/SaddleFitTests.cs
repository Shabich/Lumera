using Xunit;
using Lumera.Core;
using Xunit.Abstractions;
namespace Lumera.Tests;
/// <summary>Chaque selle est posée sur le dos de sa bête.</summary>
public class SaddleFitTests
{
    [Fact]
    public void LeCavalierToucheLeDosDeChaqueMonture()
    {
        foreach (var (s, saddle) in Saddles.All)
        {
            var m = Creatures.Get(s);
            var tops = new List<float>();
            // Le dessus du corps sous la selle : un rayon vertical sur une petite grille.
            for (var x = -0.18f; x <= 0.19f; x += 0.09f)
            for (var z = -0.3f; z <= 0.31f; z += 0.1f)
            {
                float? top = null;
                foreach (var t in m.Triangles)
                {
                    if (t.Limb is not (Limb.Body or Limb.Tail or Limb.Neck2)) continue;
                    var (px, pz) = (x, z - (float)saddle.Ahead);
                    var d = (t.B.Z - t.C.Z) * (t.A.X - t.C.X) + (t.C.X - t.B.X) * (t.A.Z - t.C.Z);
                    if (MathF.Abs(d) < 1e-7f) continue;
                    var a = ((t.B.Z - t.C.Z) * (px - t.C.X) + (t.C.X - t.B.X) * (pz - t.C.Z)) / d;
                    var b = ((t.C.Z - t.A.Z) * (px - t.C.X) + (t.A.X - t.C.X) * (pz - t.C.Z)) / d;
                    if (a < -1e-4f || b < -1e-4f || a + b > 1.0001f) continue;
                    var y = a * t.A.Y + b * t.B.Y + (1 - a - b) * t.C.Y;
                    if (top is null || y > top) top = y;
                }
                if (top is { } h) tops.Add(h);
            }
            tops.Sort();
            Assert.NotEmpty(tops);
            // Ni dans le vide, ni enfoncé : entre le milieu du dos et le haut des trois quarts.
            Assert.True(saddle.Height >= tops[tops.Count / 2] - 0.08 && saddle.Height <= tops[tops.Count * 3 / 4] + 0.08,
                $"{s} : selle {saddle.Height}, dos {tops[tops.Count / 2]:F2} à {tops[tops.Count * 3 / 4]:F2}");
        }
        // Les cuisses du cavalier assis sont là où le dit la constante.
        var rider = Creatures.Get(Species.Veilleur);
        var hip = rider.Pivots[Limb.LegFL].Y;
        var back = rider.Triangles.Where(t => t.Limb == Limb.LegFL).SelectMany(t => new[] { t.A, t.B, t.C }).Max(v => v.Z);
        Assert.InRange(hip - back - Saddles.HipHeight, -0.05, 0.05);
    }
}
