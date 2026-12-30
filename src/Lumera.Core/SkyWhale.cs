using System.Numerics;

namespace Lumera.Core;

/// <summary>La baleine céleste : près de cinquante blocs de long, un dos où l'on marche et où poussent des jardins.</summary>
public static partial class Creatures
{
    private static CreatureModel SkyWhale()
    {
        const int Back = 0x2E4A86, Side = 0x4A74B8, Belly = 0xD8E8F8, Glow = 0x8FFFF0, Violet = 0xB58CFF, Ink = 0x10142A,
            Moss = 0x5CB878, Leaf = 0x3E9A6E, Bloom = 0xF2A6E8, Bark = 0x7A5A48, Stone = 0xD8D4E4;
        var m = new Model();
        // Ce qu'on ne traverse pas : les mêmes formes que le dessin, sans le jardin.
        var solids = new List<WhaleDeck.Solid>();
        void Firm(Limb limb, float half, float y0, float y1, float z0, float z1) => solids.Add(new(limb,
            new(0, (y0 + y1) / 2, (z0 + z1) / 2), Quaternion.Identity, new(half, (y1 - y0) / 2, (z1 - z0) / 2)));
        // On dessine au quart, puis on agrandit : huit pixels de texture par bloc.
        const float K = 0.25f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z) * K;
        Func<Pixel, Paint> Skin(int salt, bool belly) => px =>
        {
            int gx = px.X / 4, gy = px.Y / 4;
            if (px.Face == Face.Bottom) return px.Y % 8 < 2 ? Pelt.Tone(Belly, 0.8f) : Belly;
            if (px.Face == Face.Top)
                return Pelt.Grain(px.X / 9, px.Y / 9, salt, 3) == 0 ? Pelt.Grain(gx, gy, salt + 2, 3) == 0 ? Leaf : Moss
                    : Pelt.Grain(gx, gy, salt, 4) == 0 ? Pelt.Tone(Back, 1.18f) : Back;
            // Sur les flancs : le ventre strié, un liseré de lumière, puis le dos qui s'assombrit.
            if (belly && px.Y < px.Rows * 3 / 10) return px.Y % 5 < 2 ? Pelt.Tone(Belly, 0.78f) : Belly;
            if (belly && px.Y < px.Rows * 3 / 10 + 2) return new Paint(px.X % 12 < 7 ? Glow : Side, px.X % 12 < 7);
            if (Pelt.Grain(gx, gy, salt + 1, 41) == 0) return new Paint(Violet, true);
            if (Pelt.Grain(gx / 2, gy / 2, salt + 3, 17) == 0) return Pelt.Tone(Stone, 0.85f);
            var tone = px.Y > px.Rows * 7 / 10 ? Back : Side;
            return Pelt.Grain(gx, gy, salt, 5) == 0 ? Pelt.Tone(tone, 1.15f) : tone;
        };
        void Block(Limb limb, float x0, float x1, float y0, float y1, float z0, float z1, Func<Pixel, Paint> paint) =>
            m.Box(limb, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), paint);
        // Un tronçon arrondi : un cœur, des flancs plus larges et moins hauts.
        void Round(Limb limb, WhaleDeck.Slice s, int salt)
        {
            var h = s.Top - s.Bottom;
            Block(limb, -s.Half + 1.5f, s.Half - 1.5f, s.Bottom, s.Top, s.Z0, s.Z1, Skin(salt, true));
            Block(limb, -s.Half + 0.6f, s.Half - 0.6f, s.Bottom + h * 0.1f, s.Top - h * 0.14f, s.Z0 + 0.05f, s.Z1 - 0.05f, Skin(salt + 1, true));
            Block(limb, -s.Half, s.Half, s.Bottom + h * 0.2f, s.Top - h * 0.32f, s.Z0 + 0.1f, s.Z1 - 0.1f, Skin(salt + 2, true));
            Firm(limb, s.Half - 0.6f, s.Bottom, s.Top, s.Z0, s.Z1);
            Firm(limb, s.Half, s.Bottom + h * 0.2f, s.Top - h * 0.32f, s.Z0, s.Z1);
        }

        m.Pivots[Limb.Body] = V(0, 5, 0);
        for (var i = 0; i < WhaleDeck.Body.Length; i++) Round(Limb.Body, WhaleDeck.Body[i], 91 + i * 4);
        // Le museau, la mâchoire claire et la ligne de la bouche.
        Block(Limb.Body, -3.5f, 3.5f, 2.6f, 6, -25.6f, -24, Skin(83, false));
        Block(Limb.Body, -5.2f, 5.2f, 0.9f, 2.6f, -24.6f, -17, px => px.Face is Face.Top ? Ink : px.Y % 5 < 2 ? Pelt.Tone(Belly, 0.8f) : Belly);
        Firm(Limb.Body, 3.5f, 2.6f, 6, -25.6f, -24);
        Firm(Limb.Body, 5.2f, 0.9f, 2.6f, -24.6f, -17);
        Block(Limb.Body, -5.25f, 5.25f, 2.55f, 2.95f, -24.65f, -15, _ => Ink);
        foreach (var side in (float[])[-1, 1])
        {
            // Un œil calme, petit pour sa taille, sous une paupière lourde.
            var x = side * 7.5f;
            Block(Limb.Body, x - 0.25f, x + 0.25f, 3.6f, 5, -16.4f, -14.4f, _ => Ink);
            Block(Limb.Body, x - 0.32f, x + 0.32f, 3.9f, 4.7f, -15.9f, -15, _ => new Paint(Glow, true));
            Block(Limb.Body, x - 0.36f, x + 0.36f, 3.9f, 4.7f, -15.55f, -15.2f, _ => Ink);
            Block(Limb.Body, x - 0.4f, x + 0.4f, 4.75f, 5.4f, -16.8f, -14, Skin(87, false));
            // Les coquillages accrochés à la tête.
            for (var i = 0; i < 9; i++)
            {
                float bz = -23 + i * 1.35f, by = 6 - i % 3 * 0.9f, bx = side * (bz < -21 ? 5 : bz < -18 ? 6.5f : 7.5f);
                Block(Limb.Body, bx - 0.3f, bx + 0.3f, by - 0.35f, by + 0.35f, bz, bz + 0.7f, _ => Stone);
            }
        }

        // Le jardin du dos, sur les bords pour laisser un chemin au milieu.
        void Tree(float x, float ground, float z, float tall, int leaves)
        {
            Block(Limb.Body, x - 0.3f, x + 0.3f, ground, ground + tall, z - 0.3f, z + 0.3f, _ => Bark);
            Func<Pixel, Paint> crown = px => Pelt.Grain(px.X / 3, px.Y / 3, 61, 4) == 0 ? new Paint(Glow, true) : Pelt.Grain(px.X / 2, px.Y / 2, 63, 3) == 0 ? Pelt.Tone(leaves, 1.2f) : leaves;
            Block(Limb.Body, x - 1.5f, x + 1.5f, ground + tall - 0.4f, ground + tall + 0.9f, z - 1.5f, z + 1.5f, crown);
            Block(Limb.Body, x - 0.9f, x + 0.9f, ground + tall + 0.9f, ground + tall + 1.8f, z - 0.9f, z + 0.9f, crown);
        }
        Tree(-5, 10, -8, 3.2f, Leaf);
        Tree(5.2f, 10, -4, 2.2f, Bloom);
        Tree(-5.4f, 10, 1, 2, Moss);
        Tree(4, 9, 8, 2.8f, Leaf);
        Tree(-3.5f, 9, -16, 1.6f, Moss);
        // Un petit sanctuaire : deux piliers, un linteau et un cristal.
        foreach (var side in (float[])[-1, 1])
            Block(Limb.Body, side * 2.4f - 0.4f, side * 2.4f + 0.4f, 10, 13, -2.4f, -1.6f, _ => Stone);
        Block(Limb.Body, -3.4f, 3.4f, 13, 13.7f, -2.6f, -1.4f, _ => Stone);
        Block(Limb.Body, -0.4f, 0.4f, 13.7f, 14.9f, -2.4f, -1.6f, _ => new Paint(Glow, true));
        for (var i = 0; i < 26; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * (3.4f + i % 5 * 0.6f), z = -11 + i * 0.55f, tall = 0.4f + i % 4 * 0.2f;
            var color = i % 3 == 0 ? Bloom : i % 3 == 1 ? Glow : Violet;
            Block(Limb.Body, x, x + 0.15f, 10, 10 + tall, z, z + 0.15f, _ => Leaf);
            Block(Limb.Body, x - 0.15f, x + 0.3f, 10 + tall, 10 + tall + 0.35f, z - 0.15f, z + 0.3f, _ => new Paint(color, true));
        }

        // Les nageoires : des volumes pleins, larges, au bout arrondi (pas de pointes).
        Func<Pixel, Paint> Fin(int salt) => px =>
        {
            var tone = Pelt.Grain(px.X / 4, px.Y / 4, salt, 5) == 0 ? Pelt.Tone(Side, 1.15f) : Side;
            if (px.Face == Face.Top) return px.Y % 10 < 2 ? new Paint(Violet, true) : (Paint)tone;
            if (px.Face == Face.Bottom) return px.Y % 8 < 2 ? Pelt.Tone(Belly, 0.8f) : Belly;
            return px.Y == 0 && px.X % 12 < 7 ? new Paint(Glow, true) : (Paint)tone;
        };
        // Des tronçons bout à bout : la largeur et l'épaisseur disent la forme.
        void Paddle(Limb limb, Vector3 from, Vector3 to, int salt, params (float Wide, float Thick)[] steps)
        {
            for (var i = 0; i < steps.Length; i++)
            {
                // Les deux derniers tronçons sont plus courts, pour un bout arrondi.
                float At(int k) => k == steps.Length ? 1 : k == steps.Length - 1 ? 0.92f : k * 0.82f / (steps.Length - 2);
                Vector3 a = Vector3.Lerp(from, to, At(i)), b = Vector3.Lerp(from, to, At(i + 1));
                m.Beam(limb, a, b, steps[i].Wide * K, steps[i].Thick * K, Fin(salt + i));
                // Le même tour que « Beam ».
                var d = Vector3.Normalize(b - a);
                solids.Add(new(limb, (a + b) / 2 / K, Quaternion.CreateFromYawPitchRoll(MathF.Atan2(d.X, d.Z), -MathF.Asin(d.Y), 0),
                    new(steps[i].Wide / 2, steps[i].Thick / 2, (b - a).Length() / K / 2)));
            }
        }

        // La queue, qui ondule doucement, et la grande nageoire à plat.
        m.Pivots[Limb.Tail] = V(0, 5.5f, 11);
        Round(Limb.Tail, new WhaleDeck.Slice(10.2f, 17.5f, 4.5f, 3, 8.4f), 131);
        m.Pivots[Limb.Tail2] = V(0, 5.5f, 17);
        Round(Limb.Tail2, new WhaleDeck.Slice(16.6f, 23, 2.8f, 4, 7.2f), 135);
        foreach (var side in (float[])[-1, 1])
            // Les deux lobes sont à peine décalés en hauteur : deux faces confondues scintilleraient.
            Paddle(Limb.Tail2, V(side * 0.6f, 5.6f + side * 0.02f, 21.8f), V(side * 12.5f, 5.9f + side * 0.02f, 27.5f), 151,
                (4.6f, 1.2f), (6, 1), (6.6f, 0.85f), (5.6f, 0.7f), (3.8f, 0.55f));
        // Les immenses nageoires : de longues rames, comme celles des baleines à bosse.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = V(side * 7, 3, -8);
            Paddle(limb, V(side * 6.8f, 3, -8), V(side * 23, 0.6f, 2), 171,
                (5, 1.8f), (6.4f, 1.5f), (7, 1.25f), (6.2f, 1), (4.8f, 0.8f), (2.8f, 0.6f));
        }
        m.Scale(1 / K);
        return new(Species.Baleine, "Baleine céleste",
            "Immense, elle passe lentement entre les îles flottantes. On peut se poser sur son dos et s'y promener.", 1.6f, 2.2f, m.Pivots) { Triangles = m.Tris, Solids = solids };
    }
}
