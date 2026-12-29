using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// La chaîne de la mer : les aiguillettes en grands bancs, le requin-lanterne qui les chasse,
/// et les crabes qui arpentent le fond.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel Needlefish()
    {
        const int Back = 0x3A5C8C, Silver = 0xC8DCEC, Belly = 0xF4FAFF, Line = 0x58E0C8, Ink = 0x14101E;
        var m = new Model();
        Func<Pixel, Paint> skin = px =>
            px.Face == Face.Top ? Back : px.Face == Face.Bottom ? Belly
            : px.Y == px.Rows / 2 ? new Paint(Line, true) : px.Y > px.Rows / 2 ? (px.X % 2 == 0 ? Silver : Back) : Belly;
        Func<float, float, float, Paint> fin = (_, _, _) => (Paint)Back;
        m.Pivots[Limb.Body] = At(0, 0.1f, 0);
        m.Box(Limb.Body, At(0, 0.1f, 0), At(0.05f, 0.09f, 0.3f), skin);
        m.Box(Limb.Body, At(0, 0.095f, -0.19f), At(0.035f, 0.055f, 0.09f), px =>
            px.Face is Face.Left or Face.Right && px.Y == px.Rows - 2 && px.X == 1 ? Ink : skin(px));
        m.Flap(Limb.Body, At(0, 0.14f, 0), At(0, 0.2f, 0.09f), At(0, -0.5f, 0.87f), 0.05f, fin);
        m.Pivots[Limb.Tail] = At(0, 0.1f, 0.15f);
        foreach (var up in (float[])[-1, 1])
            m.Flap(Limb.Tail, At(up * 0.005f, 0.1f + up * 0.008f, 0.14f), At(up * 0.005f, 0.1f + up * 0.085f, 0.27f), At(0, 1, -up * 0.7f), 0.05f, fin);
        m.Scale(1.7f);
        return new(Species.Aiguillette, "Aiguillette d'argent", "Se serre en grands bancs qui tournent et se fendent devant les chasseurs.",
            1.5f, 4.2f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Shark()
    {
        const int Back = 0x2E3A5E, Flank = 0x4A5C88, Belly = 0xDCE4F0, Glow = 0x58E0C8, Ink = 0x0C0A16, Gill = 0x1E2640;
        var m = new Model();
        Func<Pixel, Paint> skin = px =>
        {
            if (px.Face == Face.Top) return Pelt.Grain(px.X / 2, px.Y / 2, 71, 5) == 0 ? Flank : Back;
            if (px.Face == Face.Bottom) return Belly;
            var half = px.Rows / 2;
            // Une rangée de lanternes le long du flanc : c'est ce qui le trahit dans le noir.
            if (px.Y == half && px.X % 3 == 1) return new Paint(Glow, true);
            return px.Y < half - 1 ? Belly : px.Y < half + 2 ? Flank : Back;
        };
        // Des nageoires de requin : en faux, pointues, d'un seul bleu nuit.
        Func<Vector2, float, Paint> fin = (p, edge) => edge < 0.02f ? Gill : Back;

        m.Pivots[Limb.Body] = At(0, 0.6f, 0);
        m.Beam(Limb.Body, At(0, 0.6f, -0.85f), At(0, 0.62f, -0.1f), 0.52f, 0.62f, skin);
        m.Beam(Limb.Body, At(0, 0.62f, -0.15f), At(0, 0.6f, 0.65f), 0.44f, 0.54f, skin);
        m.Beam(Limb.Body, At(0, 0.6f, 0.6f), At(0, 0.6f, 1.15f), 0.26f, 0.32f, skin);
        // Le grand aileron du dos, puis un petit.
        m.Sheet(Limb.Body, At(0, 0.88f, -0.3f), Vector3.UnitZ, Vector3.UnitY,
            [new(0, 0), new(0.22f, 0.34f), new(0.46f, 0.66f), new(0.6f, 0.7f), new(0.52f, 0.44f), new(0.5f, 0.18f), new(0.66f, 0)], fin);
        m.Sheet(Limb.Body, At(0, 0.74f, 0.68f), Vector3.UnitZ, Vector3.UnitY,
            [new(0, 0), new(0.2f, 0.22f), new(0.3f, 0.24f), new(0.24f, 0.1f), new(0.32f, 0)], fin);
        foreach (var side in (float[])[-1, 1])
        {
            // Les longues nageoires des côtés, portées vers le bas et l'arrière.
            m.Sheet(Limb.Body, At(side * 0.22f, 0.44f, -0.42f), Vector3.Normalize(new(side, -0.42f, 0)), Vector3.UnitZ,
                [new(0, -0.18f), new(0.45f, -0.02f), new(0.86f, 0.36f), new(0.9f, 0.5f), new(0.5f, 0.28f), new(0.2f, 0.22f), new(0, 0.26f)], fin);
            // Trois fentes de branchies.
            for (var i = 0; i < 3; i++) m.Box(Limb.Body, At(side * 0.263f, 0.6f, -0.58f + i * 0.1f), At(0.012f, 0.26f, 0.035f), _ => Gill);
        }

        // La tête en pioche : une large barre plate, les yeux tout au bout.
        m.Pivots[Limb.Head] = At(0, 0.6f, -0.82f);
        m.Beam(Limb.Head, At(0, 0.6f, -0.8f), At(0, 0.59f, -1.12f), 0.4f, 0.4f, skin);
        m.Box(Limb.Head, At(0, 0.6f, -1.25f), At(0.62f, 0.17f, 0.34f), skin);
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.44f, 0.6f, -1.23f), At(0.28f, 0.14f, 0.27f), skin);
            m.Box(Limb.Head, At(side * 0.66f, 0.6f, -1.19f), At(0.18f, 0.12f, 0.22f), skin);
            m.Box(Limb.Head, At(side * 0.755f, 0.61f, -1.21f), At(0.02f, 0.07f, 0.09f), px => px.X == 0 && px.Y == 1 ? new Paint(Belly, true) : (Paint)Ink);
        }
        // La gueule, un simple trait sous la tête.
        m.Box(Limb.Head, At(0, 0.405f, -1.0f), At(0.3f, 0.02f, 0.2f), _ => Ink);

        // La queue : un grand lobe en haut, un petit en bas.
        m.Pivots[Limb.Tail] = At(0, 0.6f, 1.12f);
        m.Beam(Limb.Tail, At(0, 0.6f, 1.1f), At(0, 0.6f, 1.45f), 0.14f, 0.2f, skin);
        m.Sheet(Limb.Tail, At(0, 0.6f, 1.36f), Vector3.UnitZ, Vector3.UnitY,
            [new(0, 0.08f), new(0.3f, 0.34f), new(0.72f, 0.82f), new(0.86f, 0.84f), new(0.6f, 0.36f), new(0.34f, 0), new(0.5f, -0.4f), new(0.38f, -0.42f), new(0.16f, -0.16f), new(0, -0.08f)], fin);
        return new(Species.Requin, "Requin-marteau", "Patrouille au large et fond sur les bancs. Les plongeurs ne l'intéressent pas.",
            1.6f, 5.2f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Crab()
    {
        const int Shell = 0xE0603C, Dark = 0x9A3626, Pale = 0xF8C08A, Ink = 0x14101E, Glow = 0xFFE08A;
        var m = new Model();
        Func<Pixel, Paint> shell = px =>
            px.Face == Face.Bottom ? Pale : px.Face == Face.Top && Pelt.Grain(px.X / 2, px.Y / 2, 81, 4) == 0 ? Dark
            : px.Face == Face.Top && (px.X + px.Y) % 7 == 0 ? Pale : Shell;
        m.Pivots[Limb.Body] = At(0, 0.22f, 0);
        m.Box(Limb.Body, At(0, 0.22f, 0), At(0.46f, 0.14f, 0.32f), shell);
        m.Box(Limb.Body, At(0, 0.3f, 0.02f), At(0.32f, 0.07f, 0.24f), shell);
        foreach (var side in (float[])[-1, 1])
        {
            // Les yeux au bout de leurs tiges.
            m.Beam(Limb.Body, At(side * 0.08f, 0.28f, -0.15f), At(side * 0.11f, 0.4f, -0.19f), 0.03f, 0.03f, _ => Dark);
            m.Box(Limb.Body, At(side * 0.11f, 0.42f, -0.19f), At(0.055f, 0.055f, 0.055f), px => px.Face == Face.Near && px.X == 0 ? new Paint(Glow, true) : (Paint)Ink);
            // La pince, forte, portée devant.
            var arm = side < 0 ? Limb.ArmL : Limb.ArmR;
            m.Pivots[arm] = At(side * 0.22f, 0.22f, -0.1f);
            m.Beam(arm, At(side * 0.22f, 0.22f, -0.1f), At(side * 0.34f, 0.24f, -0.24f), 0.07f, 0.07f, _ => Shell);
            m.Box(arm, At(side * 0.34f, 0.25f, -0.34f), At(0.14f, 0.11f, 0.16f), shell);
            m.Box(arm, At(side * 0.3f, 0.29f, -0.46f), At(0.05f, 0.05f, 0.12f), _ => Pale);
            m.Box(arm, At(side * 0.38f, 0.21f, -0.45f), At(0.05f, 0.045f, 0.1f), _ => Dark);
        }
        // Trois pattes par côté, réparties sur quatre membres qui alternent.
        foreach (var (limb, side, z) in ((Limb, float, float)[])
                 [(Limb.LegFL, -1, -0.06f), (Limb.LegBL, -1, 0.06f), (Limb.LegFL, -1, 0.17f), (Limb.LegFR, 1, -0.06f), (Limb.LegBR, 1, 0.06f), (Limb.LegFR, 1, 0.17f)])
        {
            if (!m.Pivots.ContainsKey(limb)) m.Pivots[limb] = At(side * 0.2f, 0.2f, z);
            Vector3 root = At(side * 0.2f, 0.2f, z), knee = At(side * 0.4f, 0.27f, z * 1.4f), foot = At(side * 0.5f, 0, z * 1.8f);
            m.Beam(limb, root, knee, 0.055f, 0.055f, _ => Shell);
            m.Beam(limb, knee, foot, 0.04f, 0.04f, _ => Dark);
        }
        m.Scale(1.25f);
        return new(Species.Crabe, "Crabe corail", "Marche de côté sur le fond et pince l'eau quand on l'approche.", 0.7f, 2.1f, m.Pivots) { Triangles = m.Tris };
    }
}

public sealed partial class Wildlife
{
    /// <summary>Les poissons mangés pendant ce pas : retirés ensuite.</summary>
    private readonly List<Creature> _eaten = [];

    public static bool IsSea(Species s) => s is Species.Etincelle or Species.Hippocampe or Species.Aiguillette or Species.Requin or Species.Crabe;

    /// <summary>Peuple la mer autour d'un joueur : bancs d'argent, crabes sur le fond, un requin au large.</summary>
    private void SummonSea(World world, Presence near)
    {
        var angle = random.NextDouble() * Math.Tau;
        var distance = 6 + random.NextDouble() * 24;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        var floor = world.Generator.HeightAt((int)Math.Floor(x), (int)Math.Floor(z));
        var depth = WorldConst.SeaLevel - floor;
        if (depth < 3 || !Water(world, x, floor + 2, z)) return;
        int Around(Species s, double reach) => _creatures.Count(c => c.Species == s && Distance2(c, near) < reach * reach);

        if (depth >= 6 && Around(Species.Aiguillette, 50) < 40)
        {
            var y = floor + 3 + random.NextDouble() * (depth - 4);
            for (var i = 0; i < 20; i++)
            {
                var fish = Add(Species.Aiguillette, x + Math.Cos(i * 2.4) * (1 + i % 4 * 0.6), y + (i % 5) * 0.3, z + Math.Sin(i * 2.4) * (1 + i % 4 * 0.6));
                (fish.AnchorX, fish.AnchorY, fish.AnchorZ, fish.Anim) = (x, fish.Y, z, Anim.Marche);
            }
        }
        if (Around(Species.Crabe, 40) < 6)
            for (var i = random.Next(1, 4); i > 0; i--)
            {
                double cx = x + random.NextDouble() * 6 - 3, cz = z + random.NextDouble() * 6 - 3;
                var bed = world.Generator.HeightAt((int)Math.Floor(cx), (int)Math.Floor(cz));
                if (Water(world, cx, bed + 1.5, cz)) Add(Species.Crabe, cx, bed + 1, cz);
            }
        if (depth >= 7 && Around(Species.Requin, 70) == 0)
        {
            var shark = Add(Species.Requin, x, floor + depth * 0.55, z);
            (shark.AnchorX, shark.AnchorY, shark.AnchorZ, shark.Anim) = (x, shark.Y, z, Anim.Marche);
            shark.Timer = 4 + random.NextDouble() * 6;
        }
    }

    /// <summary>Le requin tourne au large, puis fonce sur le poisson le plus proche, le mange et se calme.</summary>
    private void Hunt(World world, Creature c, double dt)
    {
        c.Timer -= dt;
        Creature? prey = null;
        if (c.Timer <= 0)
            prey = _creatures.Where(o => o.Species is Species.Aiguillette or Species.Etincelle && !_eaten.Contains(o))
                .OrderBy(o => Far2(o, c)).FirstOrDefault(o => Far2(o, c) < 22 * 22);

        double vx, vy, vz;
        if (prey is not null)
        {
            (vx, vy, vz) = (prey.X - c.X, prey.Y - c.Y, prey.Z - c.Z);
            c.Anim = Anim.Fuite;
            if (Far2(prey, c) < 1.4 * 1.4)
            {
                _eaten.Add(prey);
                c.Timer = 14 + random.NextDouble() * 14;
                c.Anim = Anim.Curieux;
            }
        }
        else
        {
            // La ronde : un grand cercle autour de son coin de mer.
            double dx = c.X - c.AnchorX, dz = c.Z - c.AnchorZ, radius = Math.Max(0.1, Math.Sqrt(dx * dx + dz * dz));
            var pull = Math.Clamp((radius - 11) / 4, -1, 1);
            (vx, vy, vz) = (-dz / radius - dx / radius * pull, (c.AnchorY - c.Y) * 0.2, dx / radius - dz / radius * pull);
            c.Anim = Anim.Marche;
        }
        var length = Math.Max(0.01, Math.Sqrt(vx * vx + vy * vy + vz * vz));
        var model = Creatures.Get(Species.Requin);
        var step = (c.Anim == Anim.Fuite ? model.Run : model.Walk) * dt / length;
        double x = c.X + vx * step, y = Math.Min(c.Y + vy * step, WorldConst.SeaLevel - 1.2), z = c.Z + vz * step;
        c.Yaw = (float)Math.Atan2(-vx, -vz);
        if (Water(world, x, y + 0.6, z)) (c.X, c.Y, c.Z) = (x, y, z);
        else (c.AnchorX, c.AnchorZ) = (c.AnchorX - vx / length * 8, c.AnchorZ - vz / length * 8);
    }

    private static double Far2(Creature a, Creature b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z);

    /// <summary>Le banc d'aiguillettes : il dérive, tourne sur lui-même, et se fend devant un requin ou un plongeur.</summary>
    private void School(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        c.Timer += dt;
        // Tout le banc avance du même pas : ses membres ont le même âge.
        var heading = c.Timer * 0.08;
        double ax = c.AnchorX + Math.Cos(heading) * 0.7 * dt, az = c.AnchorZ + Math.Sin(heading) * 0.7 * dt;
        if (Water(world, ax, c.AnchorY, az)) (c.AnchorX, c.AnchorZ) = (ax, az);

        double dx = c.X - c.AnchorX, dz = c.Z - c.AnchorZ, radius = Math.Max(0.1, Math.Sqrt(dx * dx + dz * dz));
        var pull = Math.Clamp(radius - (2 + c.Id % 5 * 0.6), -1, 1);
        double vx = -dz / radius - dx / radius * pull, vz = dx / radius - dz / radius * pull, vy = (c.AnchorY - c.Y) * 0.6;
        c.Anim = Anim.Marche;
        var shark = _creatures.FirstOrDefault(o => o.Species == Species.Requin && Far2(o, c) < 6 * 6);
        if (shark is not null) (vx, vy, vz, c.Anim) = (c.X - shark.X, (c.Y - shark.Y) * 0.5, c.Z - shark.Z, Anim.Fuite);
        else
        {
            var diver = players.FirstOrDefault(p => Distance2(c, p) < 3.5 * 3.5 && Math.Abs(p.Y - c.Y) < 4);
            if (players.Contains(diver)) (vx, vz, c.Anim) = (c.X - diver.X, c.Z - diver.Z, Anim.Fuite);
        }
        var length = Math.Max(0.01, Math.Sqrt(vx * vx + vy * vy + vz * vz));
        var model = Creatures.Get(Species.Aiguillette);
        var step = (c.Anim == Anim.Fuite ? model.Run : model.Walk) * dt / length;
        double x = c.X + vx * step, y = Math.Min(c.Y + vy * step, WorldConst.SeaLevel - 0.6), z = c.Z + vz * step;
        c.Yaw = (float)Math.Atan2(-vx, -vz);
        if (Water(world, x, y, z)) (c.X, c.Y, c.Z) = (x, y, z);
    }

    /// <summary>Le crabe trottine de côté sur le fond, s'arrête, pince ; il détale devant un plongeur.</summary>
    private void Scuttle(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        c.Timer -= dt;
        var diver = players.FirstOrDefault(p => Distance2(c, p) < 3 * 3 && Math.Abs(p.Y - c.Y) < 3);
        if (players.Contains(diver))
        {
            // De côté : il regarde le plongeur en s'éloignant.
            c.Yaw = (float)Math.Atan2(-(diver.X - c.X), -(diver.Z - c.Z));
            (c.Anim, c.Timer) = (Anim.Fuite, 0.6);
        }
        else if (c.Timer <= 0)
        {
            c.Anim = random.Next(3) == 0 ? Anim.Curieux : Anim.Marche;
            c.Yaw = random.NextSingle() * MathF.Tau;
            c.Timer = 1.5 + random.NextDouble() * 4;
        }
        if (c.Anim is Anim.Curieux or Anim.Repos) return;
        var model = Creatures.Get(Species.Crabe);
        var speed = (c.Anim == Anim.Fuite ? model.Run : model.Walk) * dt;
        var side = c.Anim == Anim.Fuite && players.Contains(diver) && c.Id % 2 == 0 ? -1 : 1;
        // Le pas de côté : à angle droit du regard, en reculant quand il fuit.
        double x = c.X + (Math.Cos(c.Yaw) * side + (c.Anim == Anim.Fuite ? Math.Sin(c.Yaw) : 0)) * speed;
        double z = c.Z + (-Math.Sin(c.Yaw) * side + (c.Anim == Anim.Fuite ? Math.Cos(c.Yaw) : 0)) * speed;
        foreach (var up in (int[])[0, 1, -1])
        {
            var y = Math.Floor(c.Y + 0.01) + up;
            var ground = world.Peek(Cell(x, y - 1, z));
            if (ground is null || !Blocks.IsOpaque(ground.Value) || !Water(world, x, y, z)) continue;
            (c.X, c.Y, c.Z) = (x, y, z);
            return;
        }
        c.Timer = 0;
    }
}
