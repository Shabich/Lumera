using System.Numerics;

namespace Lumera.Core;

/// <summary>Les petits habitants de la mer : l'étincelle des récifs, qui nage en banc, et l'hippocampe de verre.</summary>
public static partial class Creatures
{
    private static CreatureModel Sparkfish()
    {
        const int Back = 0x2A6AA8, Side = 0x5FD0E8, Belly = 0xE8FAFF, Stripe = 0xFFD45A, Ink = 0x14101E;
        var m = new Model();
        Func<Pixel, Paint> Skin = px =>
        {
            if (px.Face == Face.Top) return Back;
            if (px.Face == Face.Bottom) return Belly;
            if (px.Y == px.Rows / 2) return new Paint(Stripe, true);
            return px.Y > px.Rows / 2 ? (px.X % 3 == 0 ? Back : Side) : Belly;
        };
        Func<float, float, float, Paint> Fin = (_, _, edge) => edge < 0.007f ? new(Stripe, true) : (Paint)Side;
        m.Pivots[Limb.Body] = At(0, 0.12f, 0);
        m.Box(Limb.Body, At(0, 0.12f, 0), At(0.07f, 0.13f, 0.22f), Skin);
        m.Box(Limb.Body, At(0, 0.12f, -0.14f), At(0.055f, 0.09f, 0.07f), px =>
            px.Face is Face.Left or Face.Right && px.Y == px.Rows - 2 && px.X == 1 ? Ink : Skin(px));
        m.Flap(Limb.Body, At(0, 0.18f, -0.03f), At(0, 0.27f, 0.08f), At(0, -0.5f, 0.87f), 0.07f, Fin);
        m.Pivots[Limb.Tail] = At(0, 0.12f, 0.11f);
        foreach (var up in (float[])[-1, 1])
            m.Flap(Limb.Tail, At(up * 0.006f, 0.12f + up * 0.01f, 0.1f), At(up * 0.006f, 0.12f + up * 0.1f, 0.25f), At(0, 1, -up * 0.7f), 0.07f, Fin);
        m.Scale(1.8f);
        return new(Species.Etincelle, "Étincelle des récifs",
            "Nage en banc au-dessus des coraux et s'écarte quand un plongeur approche.", 1.3f, 3.2f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Seahorse()
    {
        const int Skin = 0xF29AB8, Deep = 0xC0608C, Pale = 0xFFE0C8, Glow = 0x8FF0E0, Ink = 0x14101E;
        var m = new Model();
        // Des anneaux, comme une petite armure.
        Func<Pixel, Paint> Rings = px => px.Y % 3 == 0 ? Pale : px.Face == Face.Far && px.Y % 3 == 1 ? Deep : Skin;
        m.Pivots[Limb.Body] = At(0, 0.42f, 0);
        m.Box(Limb.Body, At(0, 0.4f, -0.02f), At(0.14f, 0.2f, 0.14f), Rings);
        m.Box(Limb.Body, At(0, 0.55f, 0.01f), At(0.1f, 0.12f, 0.1f), Rings);
        m.Box(Limb.Body, At(0, 0.28f, 0.01f), At(0.1f, 0.08f, 0.1f), Rings);
        m.Pivots[Limb.Head] = At(0, 0.6f, 0);
        m.Box(Limb.Head, At(0, 0.66f, -0.02f), At(0.12f, 0.12f, 0.15f), px =>
            px.Face is Face.Left or Face.Right && px.Y is 2 or 3 && px.X is 1 or 2 ? Ink : Rings(px));
        m.Beam(Limb.Head, At(0, 0.64f, -0.08f), At(0, 0.59f, -0.22f), 0.045f, 0.045f, _ => Pale);
        foreach (var (z, h) in ((float, float)[])[(-0.02f, 0.09f), (0.04f, 0.07f)])
            m.Beam(Limb.Head, At(0, 0.71f, z), At(0, 0.71f + h, z + 0.03f), 0.022f, 0.022f, _ => new Paint(Glow, true));
        // La nageoire du dos bat très vite.
        m.Pivots[Limb.WingL] = At(0, 0.44f, 0.06f);
        m.Flap(Limb.WingL, At(0, 0.42f, 0.05f), At(0, 0.5f, 0.2f), At(0, 1, -0.4f), 0.13f,
            (_, _, edge) => edge < 0.015f ? new(Glow, true) : (Paint)Deep);
        // La queue s'enroule vers l'avant.
        m.Pivots[Limb.Tail] = At(0, 0.25f, 0.02f);
        Vector3[] curl = [At(0, 0.25f, 0.02f), At(0, 0.14f, 0.05f), At(0, 0.06f, 0), At(0, 0.06f, -0.08f), At(0, 0.12f, -0.09f), At(0, 0.14f, -0.05f)];
        for (var i = 1; i < curl.Length; i++)
            m.Beam(Limb.Tail, curl[i - 1], curl[i], 0.08f - i * 0.011f, 0.08f - i * 0.011f, i % 2 == 0 ? _ => Pale : _ => Skin);
        m.Scale(1.3f);
        return new(Species.Hippocampe, "Hippocampe de verre",
            "Se tient entre les algues, au fond des mers peu profondes.", 0.2f, 0.4f, m.Pivots) { Triangles = m.Tris };
    }
}

public sealed partial class Wildlife
{
    /// <summary>Un banc d'étincelles au-dessus d'un fond marin, avec parfois un ou deux hippocampes.</summary>
    private void SummonShoal(World world, Presence near)
    {
        if (_creatures.Count(c => c.Species == Species.Etincelle && Distance2(c, near) < 40 * 40) >= 18) return;
        var angle = random.NextDouble() * Math.Tau;
        var distance = 4 + random.NextDouble() * 18;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        var floor = world.Generator.HeightAt((int)Math.Floor(x), (int)Math.Floor(z));
        var depth = WorldConst.SeaLevel - floor;
        if (depth < 4 || !Water(world, x, floor + 3, z)) return;
        var y = floor + 2 + random.NextDouble() * Math.Min(depth - 3, 6);
        for (var i = 0; i < 9; i++)
        {
            var fish = Add(Species.Etincelle, x + Math.Cos(i * 0.7) * 2, y + (i % 4) * 0.35, z + Math.Sin(i * 0.7) * 2);
            (fish.AnchorX, fish.AnchorY, fish.AnchorZ, fish.Anim) = (x, fish.Y, z, Anim.Marche);
        }
        for (var i = random.Next(0, 3); i > 0; i--)
        {
            double hx = x + random.NextDouble() * 6 - 3, hz = z + random.NextDouble() * 6 - 3;
            var bed = world.Generator.HeightAt((int)Math.Floor(hx), (int)Math.Floor(hz));
            if (!Water(world, hx, bed + 2, hz)) continue;
            var horse = Add(Species.Hippocampe, hx, bed + 1.3, hz);
            (horse.AnchorY, horse.Anim) = (horse.Y, Anim.Repos);
        }
    }

    /// <summary>Le banc tourne autour de son centre ; un plongeur proche le disperse un instant.</summary>
    private void Shoal(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        var scared = players.FirstOrDefault(p => Distance2(c, p) < 3.5 * 3.5 && Math.Abs(p.Y - c.Y) < 4);
        double dx = c.X - c.AnchorX, dz = c.Z - c.AnchorZ, radius = Math.Max(0.1, Math.Sqrt(dx * dx + dz * dz));
        var pull = Math.Clamp(radius - (1.6 + c.Id % 4 * 0.55), -1, 1);
        double vx = -dz / radius - dx / radius * pull, vz = dx / radius - dz / radius * pull;
        c.Anim = c.Species == Species.Plumet ? Anim.Vol : Anim.Marche;
        // Une présence vide a un identifiant nul et se trouve à l'origine : on vérifie qu'elle existe.
        if (players.Contains(scared))
            (vx, vz, c.Anim) = (c.X - scared.X, c.Z - scared.Z, Anim.Fuite);
        var length = Math.Max(0.01, Math.Sqrt(vx * vx + vz * vz));
        var model = Creatures.Get(c.Species);
        var speed = (c.Anim == Anim.Fuite ? model.Run : model.Walk) * dt;
        double x = c.X + vx / length * speed, z = c.Z + vz / length * speed;
        c.Yaw = (float)Math.Atan2(-vx, -vz);
        // Le même vol sert au banc (dans l'eau) et à la volée (dans l'air).
        if (c.Species == Species.Plumet ? world.Peek(Cell(x, c.Y, z)) == Block.Air : Water(world, x, c.Y, z)) (c.X, c.Z) = (x, z);
    }

    /// <summary>L'hippocampe reste sur place, monte et descend à peine.</summary>
    private static void Bob(Creature c, double dt)
    {
        c.Timer += dt;
        c.Y = c.AnchorY + Math.Sin(c.Timer * 1.4 + c.Id) * 0.12;
    }
}
