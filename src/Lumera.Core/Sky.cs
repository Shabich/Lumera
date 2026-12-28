namespace Lumera.Core;

/// <summary>Le plumet des nuages : un petit oiseau tout rond qui tourne en volée autour des îles.</summary>
public static partial class Creatures
{
    private static CreatureModel Puffbird()
    {
        const int Down = 0xF4F8FF, Sky = 0x8CC8F8, Deep = 0x4A80D0, Beak = 0xFFB050, Ink = 0x14101E;
        var m = new Model();
        Func<Pixel, Paint> Feathers = px =>
            px.Face == Face.Top ? Sky : px.Face == Face.Bottom ? Down
            : px.Y > px.Rows / 2 ? ((px.X + px.Y) % 3 == 0 ? Deep : Sky) : Down;
        m.Pivots[Limb.Body] = At(0, 0.14f, 0);
        m.Box(Limb.Body, At(0, 0.14f, 0), At(0.18f, 0.16f, 0.2f), Feathers);
        m.Box(Limb.Body, At(0, 0.19f, -0.11f), At(0.14f, 0.13f, 0.11f), px =>
            px.Face is Face.Left or Face.Right && px.Y == px.Rows - 3 && px.X == 1 ? Ink : Feathers(px));
        m.Box(Limb.Body, At(0, 0.17f, -0.19f), At(0.04f, 0.03f, 0.06f), _ => Beak);
        // Une aigrette et une longue queue, qui luisent.
        m.Beam(Limb.Body, At(0, 0.25f, -0.1f), At(0, 0.36f, -0.01f), 0.02f, 0.02f, _ => new Paint(Sky, true));
        m.Flap(Limb.Body, At(0, 0.16f, 0.09f), At(0, 0.2f, 0.36f), At(1, 0, 0), 0.1f,
            (t, _, edge) => edge < 0.012f || t > 0.75f ? new(Sky, true) : (Paint)Deep);
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.09f, 0.18f, 0);
            m.Flap(limb, At(side * 0.08f, 0.18f, 0), At(side * 0.34f, 0.2f, 0.07f), At(0, 0, 1), 0.14f,
                (t, _, edge) => edge < 0.012f ? new(Deep, true) : (Paint)(t > 0.6f ? Sky : Down));
        }
        m.Scale(1.7f);
        return new(Species.Plumet, "Plumet des nuages",
            "Vole en petite troupe au-dessus des îles flottantes.", 2.2f, 4.5f, m.Pivots) { Triangles = m.Tris };
    }
}

public sealed partial class Wildlife
{
    /// <summary>Une volée de plumets près d'un joueur monté dans le ciel des îles.</summary>
    private void SummonFlock(World world, Presence near)
    {
        if (near.Y < 300 || _creatures.Count(c => c.Species == Species.Plumet && Distance2(c, near) < 60 * 60) >= 10) return;
        var angle = random.NextDouble() * Math.Tau;
        var distance = 8 + random.NextDouble() * 20;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        var y = near.Y + random.NextDouble() * 8 - 2;
        if (world.Peek(Cell(x, y, z)) != Block.Air) return;
        for (var i = 0; i < 5; i++)
        {
            var bird = Add(Species.Plumet, x + Math.Cos(i * 1.3) * 3, y + (i % 3) * 0.6, z + Math.Sin(i * 1.3) * 3);
            (bird.AnchorX, bird.AnchorY, bird.AnchorZ, bird.Anim) = (x, bird.Y, z, Anim.Vol);
        }
    }
}
