using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Bestiaire — le golem-montagne : près de cent dix blocs de long. Il marche sur ses poings, une montagne
/// sur les épaules ; on monte sur son dos par la traîne de roches qui touche le sol derrière lui.
/// </summary>
public static partial class Creatures
{
    private enum GolemBit : byte
    {
        Rock = 1, Arm, Pale, Dark, Step, Bone, Wood, Leaf, Pine, Blossom, Ruin, Rune, Violet, Cyan, Eye, Pupil,
        Water, Foam, Vine, Flower, Lid, Moss, Mouth,
    }

    /// <summary>Les matières du golem : de grosses pierres jointes, de la mousse sur les dessus.</summary>
    private sealed class GolemStuff : IVoxelStuff
    {
        public bool Solid(byte s) => (GolemBit)s is not (GolemBit.Vine or GolemBit.Flower or GolemBit.Water or GolemBit.Foam or GolemBit.Lid);

        private static int Pick(float t, params int[] colors) => colors[Math.Min(colors.Length - 1, (int)(t * colors.Length))];

        /// <summary>À quelle grosse pierre appartient ce cube : des germes dispersés tous les sept blocs.</summary>
        private (int, int, int) Boulder((int X, int Y, int Z) c) =>
            _boulders.TryGetValue(c, out var known) ? known : _boulders[c] = Nearest(c);

        private readonly Dictionary<(int, int, int), (int, int, int)> _boulders = [];

        private static (int, int, int) Nearest((int X, int Y, int Z) c)
        {
            var p = new Vector3(c.X + 0.5f, c.Y * 1.35f + 0.5f, c.Z + 0.5f) / 7;
            int bx = (int)MathF.Floor(p.X), by = (int)MathF.Floor(p.Y), bz = (int)MathF.Floor(p.Z);
            var (best, near) = ((0, 0, 0), float.MaxValue);
            for (var x = bx - 1; x <= bx + 1; x++)
            for (var y = by - 1; y <= by + 1; y++)
            for (var z = bz - 1; z <= bz + 1; z++)
            {
                var seed = new Vector3(x + VoxelArt.Hash(x, y, z, 1), y + VoxelArt.Hash(x, y, z, 2), z + VoxelArt.Hash(x, y, z, 3));
                var d = Vector3.DistanceSquared(p, seed);
                if (d < near) (best, near) = ((x, y, z), d);
            }
            return best;
        }

        public Paint Paint(VoxelArt.Part part, byte what, (int X, int Y, int Z) c, (int X, int Y, int Z) n, int u, int v)
        {
            var s = (GolemBit)what;
            var middle = new Vector3(c.X + 0.5f, c.Y + 0.5f, c.Z + 0.5f);
            // Le grain est par cube : des quarts tous différents feraient quatre fois plus de triangles.
            var grain = VoxelArt.Hash(c.X + n.X * 101, c.Y + n.Y * 101, c.Z + n.Z * 101, 5);
            var one = VoxelArt.Hash(c.X, c.Y, c.Z, 9);
            switch (s)
            {
                case GolemBit.Rune: return new(one < 0.3f ? 0xB8FFF4 : 0x46E8D0, true);
                case GolemBit.Violet: return new(Pick(one, 0x9B6CFF, 0xB07CFF, 0xD0B0FF), true);
                case GolemBit.Cyan: return new(Pick(one, 0x46D8E8, 0x70F0F0, 0xC8FFF8), true);
                case GolemBit.Eye: return new(one < 0.25f ? 0xFFAE30 : 0xFFC040, true);
                case GolemBit.Pupil: return new(0xFFF4C0, true);
                case GolemBit.Water: return new(Pick(VoxelArt.Hash(c.X, (c.Y * 2 + v + c.X * 3) / 5, c.Z, 13), 0x5CB4EC, 0x78C8F0, 0x78C8F0, 0xA8E4FA), true);
                case GolemBit.Foam: return new(grain < 0.5f ? 0xF0FCFF : 0xC0ECFA, true);
                case GolemBit.Flower: return new(Pick(one, 0xF2A6E8, 0x8FFFF0, 0xFFD866), true);
                case GolemBit.Vine: return grain < 0.3f ? 0x6CAC52 : grain < 0.75f ? 0x4C8A44 : 0x3A7040;
                case GolemBit.Lid: return n.Y < 0 ? 0x5A5268 : n.Y == 0 && v == 0 && !part.Has(c.X, c.Y - 1, c.Z) ? 0x6A6074 : 0xB4ACAC;
                case GolemBit.Wood: return Pick(VoxelArt.Hash(c.X * 2 + u, c.Y / 3, c.Z * 2, 17), 0x5C3E30, 0x6C4A34, 0x7E5A40);
                case GolemBit.Mouth: return grain < 0.3f ? 0x2A2238 : 0x342A44;
                case GolemBit.Bone: return Pick(grain, 0xD8CCB0, 0xE8DEC4, 0xE8DEC4, 0xF6F0DC);
            }

            int color;
            if (s is GolemBit.Leaf or GolemBit.Pine or GolemBit.Blossom)
            {
                var (dark, mid, light) = s == GolemBit.Leaf ? (0x3A7A46, 0x4C9A52, 0x6CB85C) : s == GolemBit.Pine ? (0x245C4C, 0x2F7458, 0x44906A) : (0xC874A8, 0xE89CC8, 0xFAC4E0);
                color = grain < 0.22f ? dark : grain > 0.8f || n.Y > 0 && grain > 0.5f ? light : mid;
                if (part.Has(c.X + n.X, c.Y + n.Y + 1, c.Z + n.Z)) color = Pelt.Tone(color, 0.8f);
                return color;
            }
            if (s == GolemBit.Moss) color = Pick(grain, 0x4C8A40, 0x5E9E48, 0x5E9E48, 0x72B456);
            else if (s == GolemBit.Ruin)
            {
                color = Pick(one, 0xC4BCAC, 0xD2CABA, 0xDED8C8);
                if (n.Y == 0 && v == 0 && c.Y % 2 == 0) color = Pelt.Tone(color, 0.78f);
                else if (grain < 0.16f) color = 0x7C9A60;
            }
            else if (s == GolemBit.Step)
            {
                // Un vieil escalier : des dalles claires, un nez de marche plus clair encore.
                color = Pick(VoxelArt.Hash(c.X / 3, c.Y, c.Z, 19), 0xA89C88, 0xB4A890, 0xC0B49C);
                if (n.Y == 0 && v == 1) color = 0xD8CEB4;
                else if (n.Y == 0) color = Pelt.Tone(color, 0.72f);
                else if (grain < 0.12f) color = 0x8C9A70;
            }
            else
            {
                var stone = Boulder(c);
                var tone = VoxelArt.Hash(stone.Item1, stone.Item2, stone.Item3, 4);
                color = s switch
                {
                    GolemBit.Arm => Pick(tone, 0x8E8084, 0x9A8A8A, 0xA49490, 0x928488),
                    GolemBit.Pale => Pick(tone, 0xBCB2B0, 0xC6BCB6, 0xD0C6BC, 0xC0B8B8),
                    GolemBit.Dark => Pick(tone, 0x625C74, 0x6A647C, 0x726A80),
                    _ => Pick(tone, 0x8C8694, 0x98919C, 0xA29AA0, 0x928A98),
                };
                // Des bancs de pierre ocre, comme dans une falaise.
                var band = c.Y + (int)(VoxelArt.Noise3(new(c.X, 0, c.Z), 11, 21) * 6);
                if (s != GolemBit.Dark && band % 11 < 2) color = Pelt.Mix(color, 0xB09878, 0.45f);
                // Les joints entre les grosses pierres.
                var (tu, tv) = n.X != 0 ? ((0, 0, 1), (0, 1, 0)) : n.Y != 0 ? ((1, 0, 0), (0, 0, 1)) : ((1, 0, 0), (0, 1, 0));
                bool Other((int X, int Y, int Z) t, int side)
                {
                    var next = (c.X + t.X * side, c.Y + t.Y * side, c.Z + t.Z * side);
                    return part.Cells.ContainsKey(next) && Boulder(next) != stone;
                }
                if (u == 0 && Other(tu, -1) || v == 0 && Other(tv, -1)) color = Pelt.Mix(color, 0x2C2840, 0.45f);
                else if (v == 1 && n.Y == 0 && Other(tv, 1)) color = Pelt.Mix(color, 0xE0D8E0, 0.2f);
                else if (grain < 0.07f) color = Pelt.Tone(color, 1.14f);
                else if (grain > 0.94f) color = Pelt.Tone(color, 0.86f);

                // La mousse couvre les dessus par plaques, et coule un peu sur les côtés.
                var cover = VoxelArt.Noise3(middle, 6.5f, 31) + VoxelArt.Noise3(middle, 2.5f, 33) * 0.35f;
                var wanted = s == GolemBit.Arm ? 0.72f : s == GolemBit.Dark ? 0.9f : s == GolemBit.Pale ? 0.66f : 0.55f;
                var mossy = cover > wanted;
                var open = !part.Has(c.X, c.Y + 1, c.Z);
                if (mossy && (n.Y > 0 || n.Y == 0 && open && (v == 1 || VoxelArt.Hash(c.X, c.Y, c.Z, 37) < 0.18f)))
                    color = Pick(grain, 0x4C8840, 0x5C9C46, 0x5C9C46, 0x74B454);
            }

            // Ombre des creux : ce qui est entouré de cubes s'assombrit.
            var (a, b) = n.X != 0 ? ((0, 1, 0), (0, 0, 1)) : n.Y != 0 ? ((1, 0, 0), (0, 0, 1)) : ((1, 0, 0), (0, 1, 0));
            var walls = 0;
            foreach (var (dx, dy, dz) in (ReadOnlySpan<(int, int, int)>)[a, (-a.Item1, -a.Item2, -a.Item3), b, (-b.Item1, -b.Item2, -b.Item3)])
                if (part.Has(c.X + n.X + dx, c.Y + n.Y + dy, c.Z + n.Z + dz)) walls++;
            // Et le bas du corps reste plus sombre que les cimes.
            var shade = (1 - 0.09f * walls) * (0.86f + 0.055f * Math.Clamp((int)(middle.Y / 11), 0, 3));
            return Pelt.Tone(color, shade);
        }
    }

    // Les articulations, de profil (z, y).
    private static Vector2 GolemShoulder => new(-14, 34);
    private static Vector2 GolemElbow => new(-8, 21);
    private static Vector2 GolemWrist => new(-22, 9);
    private static Vector2 GolemHip => new(26, 22);
    private static Vector2 GolemKnee => new(19, 13);
    private static Vector2 GolemAnkle => new(29, 5);

    /// <summary>La hauteur du sentier qui monte sur son dos, du sol (z = 59) au sommet (z = -5).</summary>
    internal static float GolemPath(float z) =>
        z >= 32 ? MathF.Max(1, 60 - z) : z >= 26 ? 28 + (32 - z) * 0.5f : MathF.Min(46, 31 + (26 - z) * 0.5f);

    private static CreatureModel MountainGolemModel()
    {
        var g = new VoxelArt();
        const byte Rock = (byte)GolemBit.Rock, Arm = (byte)GolemBit.Arm, Pale = (byte)GolemBit.Pale, Dark = (byte)GolemBit.Dark,
            Step = (byte)GolemBit.Step, Bone = (byte)GolemBit.Bone, Wood = (byte)GolemBit.Wood, Leaf = (byte)GolemBit.Leaf,
            Pine = (byte)GolemBit.Pine, Blossom = (byte)GolemBit.Blossom, Ruin = (byte)GolemBit.Ruin, Rune = (byte)GolemBit.Rune,
            Violet = (byte)GolemBit.Violet, Cyan = (byte)GolemBit.Cyan, Eye = (byte)GolemBit.Eye, Pupil = (byte)GolemBit.Pupil,
            Water = (byte)GolemBit.Water, Foam = (byte)GolemBit.Foam, Vine = (byte)GolemBit.Vine, Flower = (byte)GolemBit.Flower,
            Lid = (byte)GolemBit.Lid, Moss = (byte)GolemBit.Moss;
        var pivots = new Dictionary<Limb, Vector3> { [Limb.Body] = new(0, 28, 6) };
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        // ---------- Le corps : une cage de pierre énorme devant, la croupe basse derrière ----------
        const Limb B = Limb.Body;
        g.Rock(B, V(0, 23, 8), V(11, 9, 15), Rock);
        g.Rock(B, V(0, 22, 23), V(14, 10, 11), Rock, 2.8f);
        g.Rock(B, V(0, 28, -12), V(18, 14, 15), Rock, 2.8f);
        g.Rock(B, V(0, 35, -5), V(19, 14, 16), Rock, 2.6f);
        foreach (var side in (float[])[-1, 1])
        {
            g.Rock(B, V(side * 12, 41, -1), V(8, 6, 9), Rock);
            g.Rock(B, V(side * 10, 35, 13), V(7, 6, 8), Rock);
            g.Rock(B, V(side * 9, 29, 25), V(7, 5, 8), Pale);
            // Les pectoraux, deux dalles claires sur un creux sombre.
            g.Rock(B, V(side * 9.5f, 30, -23), V(8, 6.5f, 6), Pale, 3.2f);
            // Les épaulières : deux rochers détachés, plus hauts que la tête.
            g.Rock(B, V(side * 25, 42, -12), V(11, 9, 12), Pale, 3.2f);
            g.Rock(B, V(side * 28, 49, -9), V(7, 6, 7), Rock, 3);
        }

        // ---------- La tête, enfoncée entre les épaules ----------
        var neck = V(0, 30, -23);
        pivots[Limb.Head] = neck;
        const Limb H = Limb.Head;
        g.Rock(H, V(0, 30, -33), V(11, 10, 9.5f), Rock, 3.6f, 0.03f);
        g.Carve(H, p => p.Y < 23 && p.Z < -31);
        foreach (var side in (float[])[-1, 1])
        {
            // Les orbites : un grand creux sombre, et l'œil d'ambre au fond.
            float x0 = side < 0 ? -9 : 2, x1 = side < 0 ? -2 : 9;
            g.Carve(H, p => p.X > x0 && p.X < x1 && p.Y > 27 && p.Y < 34 && p.Z < -40);
            g.Box(H, x0, x1, 27, 34, -41, -40, Dark);
            g.Box(H, side < 0 ? -7 : 3, side < 0 ? -3 : 7, 28, 32, -42, -41, Eye);
            g.Box(H, side < 0 ? -5 : 3, side < 0 ? -3 : 5, 29, 31, -42, -41, Pupil);
            // L'arcade : lourde et claire, ses bouts retombent — un air doux, un peu triste.
            g.Box(H, side < 0 ? -6 : 1, side < 0 ? -1 : 6, 34, 38, -46, -38, Pale);
            g.Box(H, side < 0 ? -10 : 6, side < 0 ? -6 : 10, 33, 36, -46, -38, Pale);
            g.Box(H, side < 0 ? -12 : 10, side < 0 ? -10 : 12, 30, 35, -44, -37, Pale);
            // Les sourcils de mousse, qui retombent sur les tempes.
            g.Box(H, side < 0 ? -6 : 1, side < 0 ? -1 : 6, 38, 39, -46, -40, Moss);
            g.Box(H, side < 0 ? -10 : 6, side < 0 ? -6 : 10, 36, 38, -46.6f, -42, Moss);
            g.Box(H, side < 0 ? -13 : 10, side < 0 ? -10 : 13, 33, 36, -45, -41, Moss);
            g.Box(H, side < 0 ? -13 : 12, side < 0 ? -12 : 13, 29, 33, -44, -42, Moss);
            // Les pommettes.
            g.Rock(H, V(side * 9.5f, 25, -38), V(3.5f, 3, 4.5f), Pale, 3);
            // Les cornes, deux pics de pierre courbés.
            g.Tube(H, V(side * 9, 37, -33), V(side * 17, 41, -34), 3.2f, 2.3f, Pale);
            g.Tube(H, V(side * 17, 41, -34), V(side * 19, 50, -37), 2.3f, 0.9f, Pale);
        }
        // Le grand nez de pierre et les dents du haut.
        g.Box(H, -2, 2, 26, 35, -46, -41, Rock);
        g.Box(H, -3, 3, 25, 28, -47, -41, Pale);
        foreach (var x in (float[])[-5, -2, 1, 4])
            g.Box(H, x, x + 1, 22, 23, -42, -41, Bone);
        // La mousse des sourcils est déchiquetée, pas en barres.
        foreach (var (x, y, z) in g.Of(H).Cells.Where(c => c.Value == Moss).Select(c => c.Key).ToList())
        {
            var roll = VoxelArt.Hash(x, y, z, 61);
            if (roll < 0.22f) g.Of(H).Cells.Remove((x, y, z));
            else if (roll > 0.72f && z <= -44 && !g.Of(H).Has(x, y - 1, z)) g.Set(H, x, y - 1, z, Moss);
        }
        // Les runes du front.
        g.Box(H, -1, 1, 35, 38, -46.6f, -45.4f, Cyan);
        foreach (var side in (float[])[-1, 1])
            g.Box(H, side * 4 - 1, side * 4, 35, 36, -46.6f, -45.4f, Cyan);

        // Les paupières : un membre à part, qui descend pour cligner.
        pivots[Limb.Tail] = neck;
        foreach (var side in (float[])[-1, 1])
            g.Box(Limb.Tail, side < 0 ? -8 : 2, side < 0 ? -2 : 8, 31, 34, -43, -42, Lid);

        // La mâchoire carrée, ses défenses et sa barbe de mousse.
        pivots[Limb.Neck2] = V(0, 24, -28);
        const Limb J = Limb.Neck2;
        g.Rock(J, V(0, 19, -36), V(10.5f, 4, 10), Arm, 4, 0.03f);
        g.Carve(J, p => p.Y > 22);
        g.Box(J, -8, 8, 20, 22, -43, -32, (byte)GolemBit.Mouth);
        foreach (var side in (float[])[-1, 1])
        {
            // Les défenses qui remontent.
            g.Box(J, side < 0 ? -9 : 6, side < 0 ? -6 : 9, 20, 24, -47, -44, Bone);
            g.Box(J, side < 0 ? -9 : 7, side < 0 ? -7 : 9, 24, 27, -47, -45, Bone);
            g.Box(J, side < 0 ? -9 : 8, side < 0 ? -8 : 9, 27, 29, -47, -46, Bone);
        }
        for (var x = -9; x <= 8; x++)
        for (var z = -45; z <= -39; z += 2)
        {
            var roll = VoxelArt.Hash(x, 0, z, 41);
            if (roll < 0.45f || g.Bottom(J, x, z) is not { } under) continue;
            var length = (int)(roll * MathF.Max(2, 12 - MathF.Abs(MathF.Abs(x + 0.5f) - 4) * 2.4f));
            for (var y = under - length; y < under; y++) g.Set(J, x, y, z, y == under - length && roll > 0.85f ? Cyan : Vine);
        }

        // La tête avance devant les épaules : on la voit aussi de profil.
        g.Shift(H, 0, 1, -6);
        g.Shift(Limb.Tail, 0, 1, -6);
        g.Shift(J, 0, 1, -6);
        pivots[Limb.Head] = pivots[Limb.Tail] = neck + V(0, 1, -6);
        pivots[Limb.Neck2] += V(0, 1, -6);
        g.Tube(B, V(0, 31, -18), V(0, 31, -28), 8, 7, Dark);

        // ---------- Les bras : longs, énormes, aux poings posés au sol ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb up = side < 0 ? Limb.LegFL : Limb.LegFR, fore = side < 0 ? Limb.KneeFL : Limb.KneeFR, hand = side < 0 ? Limb.PawFL : Limb.PawFR;
            var shoulder = V(side * 25, GolemShoulder.Y, GolemShoulder.X);
            var elbow = V(side * 29, GolemElbow.Y, GolemElbow.X);
            var wrist = V(side * 29, GolemWrist.Y, GolemWrist.X);
            (pivots[up], pivots[fore], pivots[hand]) = (shoulder, elbow, wrist);
            g.Rock(up, shoulder, V(6, 6, 6), Rock);
            g.Tube(up, shoulder, elbow, 5.5f, 6.5f, Arm);
            g.Rock(up, elbow, V(7.5f, 7, 7.5f), Rock);
            g.Tube(fore, elbow, Vector3.Lerp(elbow, wrist, 0.85f), 6, 8.5f, Arm);
            g.Rock(fore, Vector3.Lerp(elbow, wrist, 0.6f) + V(side * 2, 2, 0), V(8, 7, 8), Pale, 3);
            // Le bracelet de runes.
            var along = wrist - elbow;
            g.Repaint(fore, p =>
            {
                var t = Vector3.Dot(p - elbow, along) / along.LengthSquared();
                return t is > 0.84f and < 0.93f && VoxelArt.Hash((int)MathF.Floor(p.X / 2), (int)MathF.Floor(p.Y / 2), (int)MathF.Floor(p.Z / 2), 43) > 0.35f;
            }, Rune);
            // Le poing : une masse, trois doigts repliés et le pouce en marches.
            g.Rock(hand, V(side * 29, 7.5f, -26), V(9, 7.5f, 9), Arm, 4, 0.04f);
            g.Carve(hand, p => p.Y < 0);
            foreach (var k in (float[])[-1, 0, 1])
            {
                var x = side * 29 + k * 6.2f;
                g.Box(hand, x - 2.6f, x + 2.6f, 0, 9, -38, -33, Pale);
                g.Box(hand, x - 2.6f, x + 2.6f, 9, 11, -36, -32, Pale);
                g.Box(hand, x - 2.2f, x + 2.2f, 0, 4, -40, -38, Rock);
                if (k < 1) g.Carve(hand, p => MathF.Abs(p.X - x - 3.1f) < 0.55f && p.Z < -33);
            }
            // Le pouce, du côté du ventre : un escalier du sol jusqu'au dessus du poing.
            float inner = side * 29 - side * 11;
            for (var i = 0; i < 16; i++)
                g.Box(hand, inner - 2.5f, inner + 2.5f, 0, i + 1, -39 + i, -38 + i, Rock);
        }

        // ---------- Les jambes : courtes et trapues ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb thigh = side < 0 ? Limb.LegBL : Limb.LegBR, shin = side < 0 ? Limb.KneeBL : Limb.KneeBR, foot = side < 0 ? Limb.PawBL : Limb.PawBR;
            var hip = V(side * 14, GolemHip.Y, GolemHip.X);
            var knee = V(side * 18, GolemKnee.Y, GolemKnee.X);
            var ankle = V(side * 18, GolemAnkle.Y, GolemAnkle.X);
            (pivots[thigh], pivots[shin], pivots[foot]) = (hip, knee, ankle);
            g.Rock(thigh, hip, V(7, 7, 7), Rock);
            g.Tube(thigh, hip, knee, 7.5f, 6, Arm);
            g.Rock(shin, knee + V(side, 0, -1), V(6.5f, 6.5f, 6.5f), Pale, 3);
            g.Tube(shin, knee, ankle, 5, 6, Arm);
            g.Repaint(shin, p => p.Y is > 8 and < 9.5f && VoxelArt.Hash((int)MathF.Floor(p.X / 2), 0, (int)MathF.Floor(p.Z / 2), 47) > 0.4f, Rune);
            g.Rock(foot, V(side * 18, 3.5f, 28), V(8, 4.5f, 9), Arm, 4, 0.03f);
            foreach (var k in (float[])[-1, 0, 1])
                g.Box(foot, side * 18 + k * 5.4f - 2, side * 18 + k * 5.4f + 2, 0, 4, 16, 20, Pale);
            g.Carve(foot, p => p.Y < 0);
        }

        // ---------- Le cœur : un cristal violet dans la poitrine, sous le menton ----------
        g.Carve(B, p => MathF.Abs(p.X) < 6 && p.Y is > 12 and < 24 && p.Z < -20);
        g.Box(B, -6, 6, 12, 24, -20, -18, Dark);
        g.Tube(B, V(0, 14, -21), V(0, 22, -23), 2.6f, 1.2f, Violet, 0);
        g.Tube(B, V(-2, 15, -20.5f), V(-5, 20, -22), 1.5f, 0.6f, Violet, 0);
        g.Tube(B, V(2, 15, -20.5f), V(5, 19, -22), 1.5f, 0.6f, Cyan, 0);
        foreach (var side in (float[])[-1, 1])
        {
            // Les côtes de pierre qui encadrent le cœur.
            for (var i = 0; i < 3; i++)
                g.Tube(B, V(side * 11, 14 + i * 4.5f, -19), V(side * 4.5f, 13 + i * 4.5f, -24), 1.8f, 1.2f, Pale);
            // Des runes en chevrons sur les pectoraux et les épaulières.
            g.Repaint(B, p => p.Z < -26 && MathF.Abs(p.X - side * 10) < 5 && MathF.Abs(p.Y - 31 + MathF.Abs(p.X - side * 10) * 0.7f) < 0.8f, Rune);
            g.Repaint(B, p => p.Z < -20 && MathF.Abs(p.X - side * 25) < 6 && MathF.Abs(p.Y - 41 + MathF.Abs(p.X - side * 25) * 0.6f) < 0.8f, Rune);
            // Sur le flanc de l'épaule, un cercle brisé, comme une rune de gardien.
            g.Repaint(B, p =>
            {
                if (side * p.X < 32) return false;
                var at = new Vector2(p.Z + 12, p.Y - 42);
                return MathF.Abs(at.Length() - 5) < 0.7f && at.Y > -3.5f || at.Length() < 1.5f;
            }, Rune);
        }

        // ---------- Le sommet : une terrasse, et les ruines des anciens ----------
        g.Carve(B, p => MathF.Abs(p.X) < 9 && p.Y > 46 && p.Z is > -19 and < -4);
        g.Fill(B, V(-10, 40, -20), V(10, 46, -4), p => p.Y < 46 && MathF.Abs(p.X) < 9 && p.Z is > -19 and < -4, Step);
        foreach (var side in (float[])[-1, 1])
        {
            g.Box(B, side * 7 - 1, side * 7 + 1, 46, side < 0 ? 55 : 51, -18, -16, Ruin);
            g.Box(B, side * 7 - 2, side * 7 + 2, 46, 47, -19, -15, Ruin);
            g.Box(B, side * 7 - 1, side * 7 + 1, 46, side < 0 ? 50 : 48, -8, -6, Ruin);
        }
        // Le linteau est rompu : il n'en reste qu'un morceau, et un bloc tombé.
        g.Box(B, -9, -1, 55, 57, -18, -16, Ruin);
        g.Box(B, -6, -4, 57, 58, -18, -16, Ruin);
        g.Box(B, 2, 5, 46, 48, -15, -12, Ruin);
        g.Box(B, -1, 1, 46, 49, -18, -16, Ruin);
        g.Tube(B, V(0, 49, -17), V(0, 52.5f, -17), 1.4f, 0.5f, Cyan, 0);

        // ---------- Le sentier : des marches anciennes, du sol jusqu'au sommet ----------
        g.Carve(B, p => MathF.Abs(p.X) < 4.5f && p.Z > -5 && p.Y > MathF.Floor(GolemPath(p.Z)));
        g.Fill(B, V(-5, -4, -5), V(5, 46, 63), p =>
        {
            if (MathF.Abs(p.X) >= 4 || p.Z is <= -5 or >= 63) return false;
            var top = MathF.Floor(GolemPath(p.Z));
            return p.Y < top && p.Y > top - (p.Z > 30 ? 5 : 3);
        }, Step);
        // Sous l'escalier, la traîne de roches qui le porte.
        for (var z = 34; z <= 58; z += 4)
        {
            var top = GolemPath(z + 1) - 5;
            g.Rock(B, V(VoxelArt.Hash(z, 0, 0, 51) * 4 - 2, top, z), V(6.5f - (z - 34) * 0.06f, 3.5f, 3.5f), z % 8 == 2 ? Dark : Rock, 2.8f);
        }
        g.Carve(B, p => p.Y < -3);
        // Des bornes à cristaux le long des marches.
        for (var z = 4; z <= 52; z += 12)
        foreach (var side in (float[])[-1, 1])
        {
            var y = MathF.Floor(GolemPath(z + 0.5f));
            g.Box(B, side * 5 - 0.5f, side * 5 + 0.5f, y - 3, y + 2, z, z + 1, Ruin);
            g.Box(B, side * 5 - 0.5f, side * 5 + 0.5f, y + 2, y + 3, z, z + 1, Cyan);
        }

        // ---------- La cascade, qui tombe du flanc droit ----------
        for (var x = 20; x <= 23; x++)
        {
            var head = 40 - (x - 20);
            for (var y = 1; y < head; y++)
            {
                var z = 3 + (x == 20 || x == 23 ? 1 : 0) + (y < 14 ? 1 : 0);
                if (!g.Of(B).Has(x, y, z)) g.Set(B, x, y, z, Water);
            }
            for (var z = -1; z <= 4; z++) g.Set(B, x - 2, head - 1, z, Water);
        }
        for (var x = 18; x <= 26; x++)
        for (var z = 2; z <= 8; z++)
        {
            var roll = VoxelArt.Hash(x, 1, z, 53);
            if (roll > 0.45f) continue;
            for (var y = 0; y <= roll * 7; y++) g.Set(B, x, y, z, Foam);
        }

        // ---------- La végétation ----------
        // Chaque arbre se pose sur la roche, à la hauteur qu'elle a à cet endroit.
        void PineTree(Limb limb, int x, int z, int height)
        {
            if (g.Top(limb, x, z) is not { } y) return;
            g.Box(limb, x, x + 1, y - 2, y + height * 0.55f, z, z + 1, Wood);
            for (var i = 0; i < height; i++)
            {
                var level = y + 2 + i;
                var wide = (height - i) * 0.36f + (i % 2 == 0 ? 0.9f : 0);
                g.Fill(limb, V(x - 5, level, z - 5), V(x + 5, level + 0.6f, z + 5),
                    p => p.Y > level && p.Y < level + 1 && new Vector2(p.X - x - 0.5f, p.Z - z - 0.5f).Length() <= wide, Pine);
            }
            g.Set(limb, x, y + height + 2, z, Pine);
        }
        void Tree(Limb limb, int x, int z, int height, float wide, byte leaves)
        {
            if (g.Top(limb, x, z) is not { } y) return;
            g.Tube(limb, V(x + 0.5f, y - 2, z + 0.5f), V(x + 1.5f, y + height, z + 0.5f), 1.1f, 0.8f, Wood, 0);
            g.Rock(limb, V(x + 1.5f, y + height + wide * 0.45f, z + 0.5f), V(wide, wide * 0.7f, wide), leaves, 2.2f, 0.25f);
            g.Rock(limb, V(x + 1.5f - wide * 0.6f, y + height - 0.5f, z + 1.5f), V(wide * 0.55f, wide * 0.45f, wide * 0.55f), leaves, 2.2f, 0.25f);
        }
        PineTree(B, -28, -12, 9);
        PineTree(B, -22, -6, 6);
        PineTree(B, -30, -18, 5);
        PineTree(B, 27, -9, 8);
        PineTree(B, -12, 4, 10);
        PineTree(B, -15, -10, 7);
        PineTree(B, 14, 2, 8);
        PineTree(B, 10, 9, 6);
        PineTree(B, -9, 14, 7);
        PineTree(B, 8, 20, 5);
        Tree(B, 14, -9, 5, 6, Leaf);
        Tree(B, -13, 20, 3, 4.5f, Leaf);
        Tree(B, 23, -16, 4, 5, Blossom);
        Tree(B, -9, 28, 3, 3.5f, Blossom);
        Tree(H, -4, -38, 3, 3.5f, Blossom);
        PineTree(H, 3, -36, 4);

        // Des gerbes de cristaux sur les épaules et la croupe.
        foreach (var (x, z, size, color) in ((int, int, float, byte)[])
                 [(32, -15, 1.3f, Violet), (-31, -8, 1.1f, Cyan), (16, 12, 0.8f, Violet), (-14, 27, 0.7f, Cyan), (-18, 6, 0.9f, Violet)])
        {
            if (g.Top(B, x, z) is not { } y) continue;
            var root = V(x + 0.5f, y - 2, z + 0.5f);
            var lean = V(Math.Sign(x) * 2.5f, 0, 0);
            g.Tube(B, root, root + V(lean.X, 10 * size, -1), 1.8f * size, 0.6f, color, 0);
            g.Tube(B, root, root + V(lean.X + 3 * size, 6 * size, 2), 1.4f * size, 0.5f, color, 0);
            g.Tube(B, root, root + V(lean.X - 3 * size, 5 * size, -2), 1.2f * size, 0.5f, color, 0);
        }

        // Des lianes qui pendent sous le ventre, les bras et les épaules ; des fleurs sur la mousse.
        foreach (var limb in (Limb[])[B, Limb.KneeFL, Limb.KneeFR, Limb.LegFL, Limb.LegFR])
        {
            var cells = g.Of(limb).Cells;
            var columns = cells.Keys.Select(k => (k.X, k.Z)).Distinct().OrderBy(k => k).ToList();
            foreach (var (x, z) in columns)
            {
                var roll = VoxelArt.Hash(x, 2, z, 57);
                if (roll > 0.03f || g.Bottom(limb, x, z) is not { } under || under < 10 || MathF.Abs(x) < 6 && z < -16) continue;
                var length = 3 + (int)(roll * 250);
                for (var y = Math.Max(1, under - length); y < under; y++)
                    g.Set(limb, x, y, z, y == Math.Max(1, under - length) && roll < 0.02f ? Flower : Vine);
            }
            foreach (var (x, z) in columns)
            {
                if (VoxelArt.Hash(x, 3, z, 59) > 0.035f || MathF.Abs(x) < 6 && z > -6 || g.Top(limb, x, z) is not { } over || over < 20) continue;
                if ((GolemBit)cells[(x, over - 1, z)] is GolemBit.Rock or GolemBit.Arm or GolemBit.Pale) g.Set(limb, x, over, z, Flower);
            }
        }

        var stuff = new GolemStuff();
        var tris = new List<Tri>();
        g.Emit(stuff, tris);

        const float Cycle = 18, Speed = 0.8f;
        static float Sway(float f) => MathF.Sin(f * MathF.Tau / 9) * 0.25f;
        static LimbPose Head(float f) => new(MathF.Sin(f * 0.23f) * 0.04f, MathF.Sin(f * 0.14f) * 0.2f);
        return new(Species.GolemMontagne, "Golem-montagne",
            "Une montagne qui marche, paisible et très lente. Monte sur son dos par l'ancien escalier qui traîne derrière lui.", Speed, Speed, pivots)
        {
            Triangles = tris,
            Grids = g.Grids(stuff),
            Bob = (_, f) => Sway(f),
            Moves = (limb, anim, f) =>
            {
                if (limb == Limb.Head) return Head(f);
                // Les paupières suivent la tête, et clignent de temps en temps.
                if (limb == Limb.Tail)
                {
                    var p = f % 6.5f;
                    var shut = anim == Anim.Sommeil ? 1 : p < 0.4f ? MathF.Sin(p / 0.4f * MathF.PI) : 0;
                    return Head(f) with { Pitch = Head(f).Pitch - 0.19f * shut };
                }
                // Il mâchonne un peu, et bâille longuement de loin en loin.
                if (limb == Limb.Neck2)
                {
                    var p = f % 37;
                    var yawn = p is > 20 and < 26 ? MathF.Pow(MathF.Sin((p - 20) / 6 * MathF.PI), 2) : 0;
                    return new(-0.02f - MathF.Sin(f * 0.9f) * 0.012f - 0.22f * yawn, 0);
                }
                var (index, part) = limb switch
                {
                    >= Limb.LegFL and <= Limb.LegBR => (limb - Limb.LegFL, 0),
                    >= Limb.KneeFL and <= Limb.KneeBR => (limb - Limb.KneeFL, 1),
                    >= Limb.PawFL and <= Limb.PawBR => (limb - Limb.PawFL, 2),
                    _ => (-1, 0),
                };
                if (index < 0) return default(LimbPose);
                var front = index < 2;
                var (root, joint, end) = front ? (GolemShoulder, GolemElbow, GolemWrist) : (GolemHip, GolemKnee, GolemAnkle);
                // Un membre à la fois, très lentement : le pied posé reste où il est.
                var (back, up) = anim == Anim.Marche
                    ? Gait.Foot(f / Cycle + index switch { 0 => 0.75f, 1 => 0.25f, 2 => 0f, _ => 0.5f }, Speed * Gait.Stance * Cycle, 3)
                    : (0, 0);
                var (upper, lower) = Gait.Reach(root, joint, end, end + new Vector2(back, up - Sway(f)));
                return new LimbPose(part == 0 ? upper : part == 1 ? lower : -(upper + lower), 0);
            },
        };
    }
}
