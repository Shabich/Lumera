using System.Numerics;

namespace Lumera.Core;

/// <summary>Un chariot sur sa voie : la case du rail, la direction de sortie et où il en est dans la case (0 à 1).</summary>
public sealed class Cart
{
    public required int Id { get; init; }
    public BlockPos Cell;
    public int Way;
    public double T, Speed;
    /// <summary>Le joueur assis dedans (-1 : personne).</summary>
    public int Rider = -1;
    /// <summary>Un chariot de la cité : chargé de minerai, il suit son circuit et n'est à personne.</summary>
    public bool Loaded;
}

/// <summary>Où dessiner un chariot : ses pieds, son cap et sa pente.</summary>
public readonly record struct CartPose(double X, double Y, double Z, float Yaw, float Pitch);

/// <summary>Sa place sur une case et sa façon d'avancer : la même chez l'hôte et chez les invités.</summary>
public static class CartMotion
{
    /// <summary>La hauteur du dessus des rails dans leur case.</summary>
    public const double Rail = 0.19;
    public const double MaxSpeed = 8, Gravity = 4.5, Friction = 0.35, Thrust = 5;

    private static (RailEnd In, RailEnd Out)? Ends(Block rail, int way)
    {
        var ends = Rails.Ends(rail);
        if (ends.Length != 2) return null;
        var o = ends[0].Way == way ? 0 : ends[1].Way == way ? 1 : -1;
        return o < 0 ? null : (ends[1 - o], ends[o]);
    }

    public static CartPose Pose(Block rail, BlockPos cell, int way, double t)
    {
        double x = cell.X + 0.5, z = cell.Z + 0.5;
        if (Ends(rail, way) is not var (from, to))
        {
            var (sx, sz) = Rails.Step(way);
            return new(x, cell.Y + Rail, z, (float)Math.Atan2(-sx, -sz), 0);
        }
        var (ix, iz) = Rails.Step(from.Way);
        var (ox, oz) = Rails.Step(to.Way);
        var y = cell.Y + Rail + from.Rise + (to.Rise - from.Rise) * t;
        double dx, dz;
        if ((from.Way ^ to.Way) == 2)
        {
            x += 0.5 * ix + (0.5 * ox - 0.5 * ix) * t;
            z += 0.5 * iz + (0.5 * oz - 0.5 * iz) * t;
            (dx, dz) = (ox, oz);
        }
        else
        {
            // Un quart de rond autour du coin entre l'entrée et la sortie.
            var a = t * Math.PI / 2;
            x += 0.5 * (ix + ox) - 0.5 * (Math.Cos(a) * ox + Math.Sin(a) * ix);
            z += 0.5 * (iz + oz) - 0.5 * (Math.Cos(a) * oz + Math.Sin(a) * iz);
            dx = Math.Sin(a) * ox - Math.Cos(a) * ix;
            dz = Math.Sin(a) * oz - Math.Cos(a) * iz;
        }
        return new(x, y, z, (float)Math.Atan2(-dx, -dz), MathF.Atan2(to.Rise - from.Rise, 1));
    }

    /// <summary>Fait demi-tour sur place.</summary>
    public static void Flip(Func<BlockPos, Block?> at, Cart c)
    {
        if (at(c.Cell) is not { } rail || Ends(rail, c.Way) is not var (from, _)) return;
        (c.Way, c.T, c.Speed) = (from.Way, 1 - c.T, -c.Speed);
    }

    /// <summary>Un instant de route. Au bout de la voie (ou contre un butoir), il s'arrête.</summary>
    public static void Advance(Func<BlockPos, Block?> at, Cart c, double dt)
    {
        if (at(c.Cell) is not { } rail || Ends(rail, c.Way) is not var (from, to))
        {
            c.Speed = 0;
            return;
        }
        // La pente tire vers le bas, le frottement freine.
        c.Speed -= (to.Rise - from.Rise) * Gravity * dt;
        c.Speed = c.Speed > 0 ? Math.Max(0, c.Speed - Friction * dt) : Math.Min(0, c.Speed + (to.Rise != from.Rise ? 0 : Friction * dt));
        c.Speed = Math.Clamp(c.Speed, -MaxSpeed, MaxSpeed);
        // En montée sans élan, il repart en arrière.
        if (c.Speed < 0) Flip(at, c);
        var left = c.Speed * dt;
        for (var guard = 0; guard < 8 && left > 0; guard++)
        {
            var room = 1 - c.T;
            if (left < room)
            {
                c.T += left;
                return;
            }
            if (Rails.Next(at, c.Cell, c.Way) is not var (next, way) || way < 0)
            {
                (c.T, c.Speed) = (1, 0);
                return;
            }
            left -= room;
            (c.Cell, c.Way, c.T) = (next, way, 0);
        }
    }
}

/// <summary>Les chariots que les joueurs ont posés. À plusieurs, l'hôte les fait rouler.</summary>
public sealed class Carts
{
    public const int Max = 64;

    private readonly List<Cart> _all = [];
    private readonly Dictionary<int, float> _push = [];
    private int _next = 1;

    public IReadOnlyList<Cart> All => _all;
    public Cart? Find(int id) => _all.FirstOrDefault(c => c.Id == id);
    public Cart? Ridden(int rider) => _all.FirstOrDefault(c => c.Rider == rider);

    /// <summary>Pose un chariot sur ce rail, tourné du côté du regard ; null s'il n'y a pas de place.</summary>
    public Cart? Place(Func<BlockPos, Block?> at, BlockPos cell, double yaw)
    {
        if (_all.Count >= Max || at(cell) is not { } rail || !Rails.IsTrack(rail) || _all.Any(c => c.Cell == cell)) return null;
        double fx = -Math.Sin(yaw), fz = -Math.Cos(yaw);
        var way = Rails.Ends(rail).MaxBy(e => Rails.Step(e.Way).X * fx + Rails.Step(e.Way).Z * fz).Way;
        var cart = new Cart { Id = _next++, Cell = cell, Way = way, T = 0.5 };
        _all.Add(cart);
        return cart;
    }

    /// <summary>On le reprend : seulement s'il est vide.</summary>
    public bool Remove(int id) => Find(id) is { Rider: < 0 } cart && _all.Remove(cart);

    public bool Board(int id, int rider)
    {
        if (Find(id) is not { Rider: < 0 } cart || Ridden(rider) is not null) return false;
        cart.Rider = rider;
        return true;
    }

    public void Leave(int rider)
    {
        if (Ridden(rider) is { } cart) cart.Rider = -1;
        _push.Remove(rider);
    }

    /// <summary>Le cavalier pousse (1), freine puis recule (-1) ou se laisse rouler (0).</summary>
    public void Push(int rider, float push)
    {
        if (float.IsFinite(push)) _push[rider] = Math.Clamp(push, -1, 1);
    }

    public void Update(Func<BlockPos, Block?> at, double dt)
    {
        dt = Math.Min(dt, 0.1);
        foreach (var cart in _all)
        {
            var push = cart.Rider >= 0 ? _push.GetValueOrDefault(cart.Rider) : 0;
            if (push > 0) cart.Speed = Math.Min(CartMotion.MaxSpeed, cart.Speed + CartMotion.Thrust * dt * push);
            else if (push < 0)
            {
                // D'abord freiner ; à l'arrêt, repartir dans l'autre sens.
                if (cart.Speed > 0.3) cart.Speed += CartMotion.Thrust * 1.5 * dt * push;
                else
                {
                    cart.Speed = 0;
                    CartMotion.Flip(at, cart);
                    cart.Speed = 1;
                    _push[cart.Rider] = 0;
                }
            }
            CartMotion.Advance(at, cart, dt);
        }
    }

    /// <summary>Remplace tout par ce que dit l'hôte.</summary>
    public void Reset(IEnumerable<Cart> carts)
    {
        _all.Clear();
        _all.AddRange(carts.Take(Max));
        _next = _all.Count == 0 ? 1 : Math.Max(_next, _all.Max(c => c.Id) + 1);
    }

    public List<CartState> Save() => [.. _all.Select(c => new CartState(c.Cell.X, c.Cell.Y, c.Cell.Z, c.Way, c.T))];

    public void Load(IEnumerable<CartState> saved)
    {
        foreach (var s in saved)
            if (_all.Count < Max && (uint)s.Y < WorldConst.Height && double.IsFinite(s.T))
                _all.Add(new Cart { Id = _next++, Cell = new(s.X, s.Y, s.Z), Way = s.Way & 3, T = Math.Clamp(s.T, 0, 1) });
    }
}

public sealed record CartState(int X, int Y, int Z, int Way, double T);

/// <summary>
/// Les chariots de la cité. Leur place se calcule à partir de l'heure seule : tout le monde les voit au
/// même endroit, sans rien envoyer. Chaque tour, ils marquent un arrêt pour qu'on puisse monter.
/// </summary>
public static class CityCarts
{
    public const double Speed = 3, Halt = 7;

    public static int CountFor(DwarfTrack track) => Math.Max(1, track.Cells.Count / 100);

    /// <summary>Le rail de la case <paramref name="i"/> d'un circuit, d'après ses voisines.</summary>
    private static (Block Rail, int Way) RailAt(IReadOnlyList<BlockPos> cells, int i)
    {
        var here = cells[i];
        var prev = cells[(i + cells.Count - 1) % cells.Count];
        var next = cells[(i + 1) % cells.Count];
        static int Toward(BlockPos a, BlockPos b) => b.Z < a.Z ? 0 : b.X > a.X ? 1 : b.Z > a.Z ? 2 : 3;
        int before = Toward(here, prev), after = Toward(here, next);
        var rail = next.Y > here.Y ? Rails.Slope(after) : prev.Y > here.Y ? Rails.Slope(before)
            : (before ^ after) == 2 ? Rails.Straight(after) : Rails.Curve(before, after);
        return (rail, after);
    }

    /// <summary>Le numéro (négatif) du chariot <paramref name="k"/> de la voie <paramref name="track"/>.</summary>
    public static int Id(int track, int k) => -(1 + track * 16 + k);

    public static (Cart Cart, Block Rail) At(DwarfCity city, int track, int k, double time)
    {
        var cells = city.Tracks[track].Cells;
        var cycle = cells.Count / Speed + Halt;
        var tau = (time + k * cycle / CountFor(city.Tracks[track]) + track * 3.1) % cycle;
        var moving = tau >= Halt;
        // La gare : au milieu du premier côté.
        var station = Station(cells);
        var run = moving ? (tau - Halt) * Speed : 0;
        var whole = (int)run;
        var i = (station + whole) % cells.Count;
        var (rail, way) = RailAt(cells, i);
        return (new Cart { Id = Id(track, k), Cell = cells[i], Way = way, T = run - whole, Speed = moving ? Speed : 0, Loaded = !city.Deep || (moving ? whole > cells.Count / 2 : tau < 3) }, rail);
    }

    /// <summary>La case où ils s'arrêtent : de plain-pied, au milieu du premier côté droit.</summary>
    public static int Station(IReadOnlyList<BlockPos> cells)
    {
        var side = 1;
        while (side < cells.Count && (cells[side].X == cells[0].X || cells[side].Z == cells[0].Z)) side++;
        return side / 2;
    }

    public static IEnumerable<(Cart Cart, Block Rail)> All(DwarfCity city, double time)
    {
        for (var t = 0; t < city.Tracks.Count; t++)
        for (var k = 0; k < CountFor(city.Tracks[t]); k++)
            yield return At(city, t, k, time);
    }
}

/// <summary>Le modèle du chariot : une caisse de chêne cerclée de fer, quatre roues, et son chargement.</summary>
public static class CartModel
{
    public const float Axle = 0.15f;

    /// <summary>Les roues tournent autour de ces quatre points.</summary>
    public static readonly (Limb Limb, Vector3 At)[] Wheels =
    [
        (Limb.LegFL, new(-0.4f, Axle, -0.34f)), (Limb.LegFR, new(0.4f, Axle, -0.34f)),
        (Limb.LegBL, new(-0.4f, Axle, 0.34f)), (Limb.LegBR, new(0.4f, Axle, 0.34f)),
    ];

    private static Vector3 At(float x, float y, float z) => new(x, y, z);

    public static IReadOnlyList<Tri> Build(bool loaded)
    {
        const int Oak = 0x8A5A34, OakDark = 0x5E3C22, Iron = 0x4A4852, Rivet = 0x8C8A98, Copper = 0xC8703C;
        var m = new Model();
        Func<Pixel, Paint> planks = px => px.Y % 5 == 0 ? OakDark : Pelt.Grain(px.X / 3 + (int)px.Face * 11, px.Y, 91, 5) == 0 ? OakDark : Oak;
        Func<Pixel, Paint> band = px => px.X % 7 == 3 && px.Y == 1 ? Rivet : Iron;
        // Le châssis et le fond.
        m.Box(Limb.Body, At(0, 0.21f, 0), At(0.62f, 0.08f, 0.98f), band);
        m.Box(Limb.Body, At(0, 0.28f, 0), At(0.76f, 0.06f, 1.0f), planks);
        foreach (var side in (float[])[-1, 1])
        {
            // Les flancs évasés et les bouts.
            m.Box(Limb.Body, At(side * 0.39f, 0.53f, 0), At(0.06f, 0.46f, 1.04f), planks);
            m.Box(Limb.Body, At(0, 0.53f, side * 0.49f), At(0.72f, 0.46f, 0.06f), planks);
            m.Box(Limb.Body, At(side * 0.4f, 0.76f, 0), At(0.09f, 0.07f, 1.1f), band);
            m.Box(Limb.Body, At(0, 0.76f, side * 0.51f), At(0.8f, 0.07f, 0.09f), band);
            foreach (var z in (float[])[-0.5f, 0.5f])
                m.Box(Limb.Body, At(side * 0.4f, 0.53f, z), At(0.1f, 0.5f, 0.1f), band);
            m.Box(Limb.Body, At(side * 0.425f, 0.5f, 0), At(0.02f, 0.06f, 1.0f), band);
            // Les tampons.
            m.Box(Limb.Body, At(side * 0.24f, 0.24f, -0.56f), At(0.1f, 0.1f, 0.08f), _ => Copper);
            m.Box(Limb.Body, At(side * 0.24f, 0.24f, 0.56f), At(0.1f, 0.1f, 0.08f), _ => Copper);
        }
        // La petite lanterne de proue.
        m.Box(Limb.Body, At(0, 0.62f, -0.55f), At(0.13f, 0.15f, 0.09f), px =>
            px.Face == Face.Near && px.X is > 0 && px.X < px.Columns - 1 && px.Y > 0 && px.Y < px.Rows - 1 ? new Paint(0xFFC860, true) : Copper);

        foreach (var (limb, at) in Wheels)
        {
            m.Pivots[limb] = at;
            // Deux carrés croisés font une roue ; le moyeu de cuivre.
            foreach (var turn in (float[])[0, MathF.PI / 4])
            {
                var up = At(0, MathF.Cos(turn), MathF.Sin(turn)) * 0.115f;
                m.Beam(limb, at - up, at + up, 0.09f, 0.23f, _ => 0x34323C);
            }
            m.Box(limb, at + At(MathF.Sign(at.X) * 0.05f, 0, 0), At(0.03f, 0.09f, 0.09f), _ => Copper);
        }

        if (loaded)
        {
            // Le minerai en tas : houille, cuivre et or qui brille.
            m.Box(Limb.Body, At(0, 0.6f, 0), At(0.68f, 0.3f, 0.9f), px => Pelt.Grain(px.X / 3, px.Y / 3 + (int)px.Face * 5, 92, 3) == 0 ? 0x23212A : 0x55504E);
            (float X, float Y, float Z, float S, int C)[] lumps =
            [
                (-0.18f, 0.78f, -0.24f, 0.24f, 0x2A2830), (0.16f, 0.8f, -0.12f, 0.22f, 0xC8703C), (-0.06f, 0.86f, 0.06f, 0.24f, 0x6A645E),
                (0.19f, 0.78f, 0.22f, 0.2f, 0x2A2830), (-0.19f, 0.79f, 0.24f, 0.2f, 0xC8703C), (0.04f, 0.93f, -0.06f, 0.15f, 0xF0B840),
                (0.08f, 0.8f, 0.33f, 0.16f, 0x6A645E),
            ];
            foreach (var l in lumps)
                m.Box(Limb.Body, At(l.X, l.Y, l.Z), new(l.S, l.S * 0.75f, l.S), Pelt.Solid(l.C, Pelt.Tone(l.C, 0.72f), 93));
            m.Box(Limb.Body, At(0.1f, 0.99f, -0.04f), At(0.07f, 0.07f, 0.07f), _ => new Paint(0xFFE890, true));
        }
        return m.Tris;
    }
}
