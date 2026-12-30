using System.Numerics;

namespace Lumera.Core;

/// <summary>Un objet tombé par terre : une pile, sa place, son âge.</summary>
public sealed class Drop
{
    public required int Id { get; init; }
    public required Stack Stack { get; set; }
    /// <summary>Le dessous de l'objet.</summary>
    public double X, Y, Z;
    public float VX, VY, VZ;
    /// <summary>Secondes passées au sol : au bout de <see cref="DroppedItems.LifeSeconds"/>, il disparaît.</summary>
    public double Age;
    /// <summary>Secondes avant qu'on puisse le ramasser.</summary>
    public double Delay;
    /// <summary>Le chunk du bloc qui l'a donné : si la fusion rend ce bloc, l'objet disparaît. Null pour le reste.</summary>
    public ChunkPos? Origin;
}

/// <summary>Un objet tombé tel qu'on l'écrit dans la sauvegarde.</summary>
public sealed record DropState(int Item, int Count, int Wear, int Enchant, double X, double Y, double Z, double Age,
    int[]? Origin = null);

/// <summary>
/// Les objets par terre. Seul l'hôte (ou le joueur seul) les fait vivre et décide qui les ramasse :
/// un objet ne peut ainsi jamais aller dans deux sacs.
/// </summary>
public sealed class DroppedItems
{
    /// <summary>Jamais plus : au-delà, le plus ancien disparaît.</summary>
    public const int Max = 256;
    public const double LifeSeconds = 900, BreakDelay = 0.5, ThrowDelay = 2;
    /// <summary>Distance de ramassage, à plat.</summary>
    public const double PickupRadius = 1.5;
    private const double Half = 0.125, Gravity = 18, MergeRadius = 1;

    private readonly List<Drop> _all = [];
    private readonly Random _dice;
    private int _nextId = 1;
    private double _sinceMerge;

    public DroppedItems(Random? dice = null) => _dice = dice ?? new Random();

    public IReadOnlyList<Drop> All => _all;
    /// <summary>Change à chaque changement visible : inutile de renvoyer aux invités ce qui n'a pas bougé.</summary>
    public int Version { get; private set; }

    public Drop? Find(int id) => _all.FirstOrDefault(d => d.Id == id);

    public Drop? Spawn(Stack stack, double x, double y, double z, Vector3 velocity = default, double delay = BreakDelay,
        ChunkPos? origin = null)
    {
        if (!Items.IsKnown(stack.Item) || stack.Count <= 0 || !double.IsFinite(x + y + z) || !float.IsFinite(velocity.LengthSquared()))
            return null;
        Drop? last = null;
        var max = Items.Get(stack.Item).MaxStack;
        for (var left = stack.Count; left > 0; left -= max)
        {
            if (_all.Count >= Max) _all.Remove(_all.MaxBy(d => d.Age)!);
            _all.Add(last = new Drop
            {
                Id = _nextId++, Stack = stack with { Count = Math.Min(left, max) }, X = x, Y = y, Z = z,
                VX = velocity.X, VY = velocity.Y, VZ = velocity.Z, Delay = delay, Origin = origin,
            });
        }
        Version++;
        return last;
    }

    /// <summary>Lâché par un joueur : part devant ses yeux, et attend avant de pouvoir être repris.</summary>
    public Drop? Throw(Stack stack, double feetX, double feetY, double feetZ, Vector3 aim)
    {
        var length = aim.Length();
        if (!float.IsFinite(length)) return null;
        aim = length > 0.01f ? aim / length : Vector3.UnitY;
        return Spawn(stack, feetX, feetY + PlayerBody.EyeHeight - 0.35, feetZ, aim * 6 + new Vector3(0, 1.5f, 0), ThrowDelay);
    }

    /// <summary>Ce que donne un bloc cassé (et la plante posée dessus, et ce que montrait un cadre).</summary>
    public void Spill(BlockPos p, Block block, Block? plant, Stack? framed, int held, int times)
    {
        var origin = p.Chunk;
        void One(int item, int count, int wear = 0, int enchant = 0) => Spawn(new Stack(item, count, wear, enchant),
            p.X + 0.5, p.Y + 0.3, p.Z + 0.5,
            new Vector3((float)(_dice.NextDouble() - 0.5) * 2, 2.5f, (float)(_dice.NextDouble() - 0.5) * 2), BreakDelay, origin);
        foreach (var (item, count) in Items.Drops(block, held)) One(item, count * Math.Clamp(times, 1, 2));
        // Le feuillage laisse parfois une jeune pousse.
        if (Growth.Sapling(block, _dice) is var sapling and > 0) One(sapling, 1);
        if (plant is { } flower)
            foreach (var (item, count) in Items.Drops(flower, held)) One(item, count);
        if (framed is not null) One(framed.Item, framed.Count, framed.Wear, framed.Enchant);
    }

    /// <summary>Le butin d'une créature, là où elle est tombée.</summary>
    public void Loot(Vector3 at, IEnumerable<(int Item, int Count)> loot)
    {
        foreach (var (item, count) in loot)
            Spawn(new Stack(item, count), at.X, at.Y, at.Z,
                new Vector3((float)(_dice.NextDouble() - 0.5) * 2.5f, 3, (float)(_dice.NextDouble() - 0.5) * 2.5f));
    }

    /// <summary>Le sac d'un veilleur tombé : les piles s'éparpillent là où il était.</summary>
    public void Scatter(IEnumerable<Stack> stacks, double x, double y, double z)
    {
        foreach (var stack in stacks)
            Spawn(stack, x, y + 0.6, z,
                new Vector3((float)(_dice.NextDouble() - 0.5) * 3, 3, (float)(_dice.NextDouble() - 0.5) * 3), ThrowDelay);
    }

    /// <summary>L'objet est-il à portée de quelqu'un qui a les pieds là ?</summary>
    public static bool InReach(Drop d, double x, double y, double z, double slack = 0)
    {
        double dx = d.X - x, dz = d.Z - z, r = PickupRadius + slack;
        return dx * dx + dz * dz <= r * r && d.Y > y - 0.75 - slack && d.Y < y + PlayerBody.EyeHeight + 0.5 + slack;
    }

    /// <summary>Retire jusqu'à ce nombre d'objets d'une pile au sol ; renvoie ce qui a été retiré.</summary>
    public Stack? Take(int id, int count)
    {
        if (count <= 0 || Find(id) is not { Delay: <= 0 } d) return null;
        var taken = Math.Min(count, d.Stack.Count);
        var stack = d.Stack with { Count = taken };
        if (taken == d.Stack.Count) _all.Remove(d);
        else d.Stack = d.Stack with { Count = d.Stack.Count - taken };
        Version++;
        return stack;
    }

    /// <summary>Le joueur seul ou l'hôte ramasse ce qui est à ses pieds ; ce qui ne tient pas reste par terre.</summary>
    public List<(Stack Stack, ChunkPos? Origin)> Collect(Bag bag, double x, double y, double z)
    {
        var got = new List<(Stack, ChunkPos?)>();
        for (var i = _all.Count - 1; i >= 0; i--)
        {
            var d = _all[i];
            if (d.Delay > 0 || !InReach(d, x, y, z)) continue;
            var room = bag.Room(d.Stack);
            if (room <= 0 || Take(d.Id, room) is not { } stack) continue;
            bag.Add(stack.Item, stack.Count, stack.Wear, stack.Enchant);
            got.Add((stack, d.Origin));
        }
        return got;
    }

    public void RemoveOrigin(ChunkPos chunk)
    {
        if (_all.RemoveAll(d => d.Origin == chunk) > 0) Version++;
    }

    public void Clear()
    {
        if (_all.Count > 0) Version++;
        _all.Clear();
    }

    /// <summary>Chute, flottaison, fusion des piles et disparition. Rien ne bouge dans un chunk non chargé.</summary>
    public void Update(Func<BlockPos, Block?> blockAt, double delta)
    {
        // Une grosse image (chargement) ne fait pas traverser le sol.
        var dt = Math.Min(delta, 0.1);
        for (var i = _all.Count - 1; i >= 0; i--)
        {
            var d = _all[i];
            if (blockAt(Cell(d.X, d.Y, d.Z)) is not { } inside) continue;
            // Devenu ramassable : les invités doivent le savoir.
            if (d.Delay > 0 && (d.Delay = Math.Max(0, d.Delay - dt)) == 0) Version++;
            if ((d.Age += dt) >= LifeSeconds)
            {
                _all.RemoveAt(i);
                Version++;
                continue;
            }
            var (x, y, z) = (d.X, d.Y, d.Z);
            Move(d, inside, blockAt, (float)dt);
            if (Math.Abs(d.X - x) + Math.Abs(d.Y - y) + Math.Abs(d.Z - z) > 0.001) Version++;
        }
        if ((_sinceMerge += dt) < 0.5) return;
        _sinceMerge = 0;
        Merge();
    }

    private static BlockPos Cell(double x, double y, double z) =>
        new((int)Math.Floor(x), Math.Clamp((int)Math.Floor(y), 0, WorldConst.Height - 1), (int)Math.Floor(z));

    private static void Move(Drop d, Block inside, Func<BlockPos, Block?> blockAt, float dt)
    {
        var liquid = Blocks.IsWater(inside) || Fluids.IsLava(inside);
        if (liquid)
        {
            // On flotte : il remonte, et se balance sous la surface.
            var above = blockAt(Cell(d.X, d.Y + 0.3, d.Z));
            var covered = above is { } a && (Blocks.IsWater(a) || Fluids.IsLava(a));
            var target = covered ? 1.5f : (float)Math.Clamp((Math.Floor(d.Y) + 0.7 - d.Y) * 4, -1, 1);
            d.VY += (target - d.VY) * Math.Min(1, dt * 8);
        }
        else d.VY = Math.Max(-20, d.VY - (float)Gravity * dt);

        // Un bloc a été posé sur lui : il remonte par-dessus.
        if (Hit(blockAt, d.X, d.Y, d.Z) is { } buried)
        {
            d.Y = buried + 0.001;
            d.VY = 0;
            return;
        }
        var grounded = false;
        var ny = d.Y + d.VY * dt;
        if (Hit(blockAt, d.X, ny, d.Z) is { } top)
        {
            if (d.VY < 0) (grounded, d.Y) = (true, Math.Min(d.Y, top + 0.001));
            d.VY = 0;
        }
        else d.Y = Math.Max(0, ny);

        var nx = d.X + d.VX * dt;
        if (Hit(blockAt, nx, d.Y, d.Z) is null) d.X = nx;
        else d.VX = 0;
        var nz = d.Z + d.VZ * dt;
        if (Hit(blockAt, d.X, d.Y, nz) is null) d.Z = nz;
        else d.VZ = 0;

        var drag = MathF.Exp(-(grounded ? 10 : liquid ? 3 : 0.8f) * dt);
        d.VX *= drag;
        d.VZ *= drag;
    }

    /// <summary>Le dessus de la boîte solide que touche un objet placé là, ou null.</summary>
    private static double? Hit(Func<BlockPos, Block?> blockAt, double x, double y, double z)
    {
        double? top = null;
        for (var cx = (int)Math.Floor(x - Half); cx <= (int)Math.Floor(x + Half); cx++)
        for (var cz = (int)Math.Floor(z - Half); cz <= (int)Math.Floor(z + Half); cz++)
        // La case du dessous compte : une clôture peut dépasser de la sienne.
        for (var cy = (int)Math.Floor(y) - 1; cy <= (int)Math.Floor(y + 2 * Half); cy++)
        {
            if (cy < 0 || cy >= WorldConst.Height || blockAt(new BlockPos(cx, cy, cz)) is not { } b || !Blocks.IsSolid(b)) continue;
            foreach (var box in Blocks.BoxesAt(b, (dx, dz) => blockAt(new BlockPos(cx + dx, cy, cz + dz)) ?? Block.Air))
                if (x + Half > cx + box.X0 && x - Half < cx + box.X1 && y + 2 * Half > cy + box.Y0 && y < cy + box.Y1 &&
                    z + Half > cz + box.Z0 && z - Half < cz + box.Z1)
                    top = Math.Max(top ?? double.MinValue, cy + box.Y1);
        }
        return top;
    }

    private void Merge()
    {
        for (var i = 0; i < _all.Count; i++)
        {
            var a = _all[i];
            if (!Stackable(a.Stack)) continue;
            var max = Items.Get(a.Stack.Item).MaxStack;
            for (var j = _all.Count - 1; j > i; j--)
            {
                var b = _all[j];
                if (b.Stack.Item != a.Stack.Item || !Stackable(b.Stack) || a.Stack.Count + b.Stack.Count > max ||
                    b.Origin != a.Origin ||
                    Math.Abs(a.X - b.X) > MergeRadius || Math.Abs(a.Y - b.Y) > MergeRadius || Math.Abs(a.Z - b.Z) > MergeRadius)
                    continue;
                a.Stack = a.Stack with { Count = a.Stack.Count + b.Stack.Count };
                (a.Age, a.Delay) = (Math.Min(a.Age, b.Age), Math.Max(a.Delay, b.Delay));
                _all.RemoveAt(j);
                Version++;
            }
        }
    }

    private static bool Stackable(Stack s) => s.Wear == 0 && s.Enchant == 0 && Items.Get(s.Item).MaxStack > 1;

    public List<DropState> Save() => [.. _all.Select(d => new DropState(d.Stack.Item, d.Stack.Count, d.Stack.Wear, d.Stack.Enchant,
        d.X, d.Y, d.Z, d.Age, d.Origin is { } o ? [o.X, o.Z] : null))];

    /// <summary>Relit une sauvegarde : ce qui est impossible est écarté ou ramené dans les limites.</summary>
    public void Load(IEnumerable<DropState?> saved)
    {
        foreach (var s in saved)
        {
            if (s is null || !Items.IsKnown(s.Item) || s.Count <= 0 || !double.IsFinite(s.Age)) continue;
            var enchant = Enchants.Clamp(s.Item, s.Enchant);
            var stack = new Stack(s.Item, Math.Min(s.Count, Items.Get(s.Item).MaxStack),
                Durability.Clamp(s.Item, s.Wear, enchant), enchant);
            if (Spawn(stack, s.X, s.Y, s.Z, default, BreakDelay, s.Origin is [var x, var z] ? new ChunkPos(x, z) : null) is { } d)
                d.Age = Math.Clamp(s.Age, 0, LifeSeconds);
        }
    }

    /// <summary>L'hôte est parti proprement : ses objets au sol deviennent les nôtres.</summary>
    public void Adopt(IReadOnlyList<Drop> others)
    {
        Clear();
        Load(others.Select(d => new DropState(d.Stack.Item, d.Stack.Count, d.Stack.Wear, d.Stack.Enchant, d.X, d.Y, d.Z, d.Age,
            d.Origin is { } o ? [o.X, o.Z] : null)));
    }
}
