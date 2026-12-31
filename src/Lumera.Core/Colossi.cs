namespace Lumera.Core;

/// <summary>
/// Les colosses (la tortue-montagne) : ils passent à travers les arbres au lieu de s'y coincer, et plus
/// aucune bête à pied ne reste prise dans un mur.
/// </summary>
public static class Colossi
{
    /// <summary>Ceux pour qui un arbre n'est pas un obstacle.</summary>
    public static bool Tramples(Species? s) => s == Species.TortueMontagne;

    /// <summary>Le haut de la carapace au-dessus des pieds : la place qu'il lui faut sous un plafond.</summary>
    public const int ShellHeight = 7;

    public static bool IsLeaves(Block b) => b is Block.Feuillage or Block.FeuillageVoute or Block.FeuillageRose
        or Block.FeuillageClair or Block.FeuillageDore or Block.AiguillesPin;

    private static bool IsTrunk(Block b) => b is Block.Tronc or Block.TroncVoute or Block.TroncArgent or Block.TroncSombre;

    /// <summary>
    /// Ce bloc fait-il partie d'un arbre ? Un feuillage, ou un tronc qui a du feuillage au-dessus de lui :
    /// les poutres d'une maison restent des murs.
    /// </summary>
    public static bool IsTree(Func<BlockPos, Block?> blockAt, BlockPos p, Block b)
    {
        if (IsLeaves(b)) return true;
        if (!IsTrunk(b)) return false;
        for (var up = 1; up <= 24; up++)
        {
            if (blockAt(p.Offset(0, up, 0)) is not { } above) return false;
            if (IsLeaves(above)) return true;
            if (!IsTrunk(above) && above != Block.Air) return false;
        }
        return false;
    }

    /// <summary>Ce bloc arrête-t-il cette bête ?</summary>
    public static bool Stops(Func<BlockPos, Block?> blockAt, BlockPos p, Block b, bool colossus) =>
        Blocks.IsSolid(b) && !(colossus && IsTree(blockAt, p, b));
}

public sealed partial class Wildlife
{
    /// <summary>
    /// Une bête à pied est-elle prise ? Un colosse, s'il ne peut plus faire un pas nulle part ; les autres,
    /// seulement si en plus leurs pieds sont dans un mur (un enclos serré n'est pas un piège).
    /// </summary>
    public static bool Stuck(World world, Creature c)
    {
        var girth = Girth(c.Species);
        int x = (int)Math.Floor(c.X), y = (int)Math.Floor(c.Y + 0.01), z = (int)Math.Floor(c.Z);
        if (world.Peek(new BlockPos(x, y, z)) is not { } feet) return false;
        var buried = Colossi.Stops(world.Peek, new BlockPos(x, y, z), feet, Colossi.Tramples(c.Species));
        if (!buried && girth <= 0) return false;
        var (px, py, pz) = (c.X, c.Y, c.Z);
        for (var turn = 0; turn < 8; turn++)
        {
            var angle = turn * Math.PI / 4;
            var moved = Step(world, c, Math.Cos(angle) * 0.6, Math.Sin(angle) * 0.6);
            (c.X, c.Y, c.Z) = (px, py, pz);
            if (moved) return false;
        }
        return true;
    }

    /// <summary>La place libre et portante la plus proche pour une bête de cette espèce, ou null.</summary>
    public static (double X, double Y, double Z)? RoomNear(World world, Species species, double px, double py, double pz, int reach = 32)
    {
        var colossus = Colossi.Tramples(species);
        var girth = Girth(species);
        var step = girth > 1 ? 2 : 1;
        for (var r = 0; r <= reach; r += step)
        for (var dz = -r; dz <= r; dz += step)
        for (var dx = -r; dx <= r; dx += step)
        {
            if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
            double x = Math.Floor(px) + dx + 0.5, z = Math.Floor(pz) + dz + 0.5;
            for (var y = (int)py + 8; y >= (int)py - 16; y--)
            {
                // Le premier sol ferme en descendant : on ne se pose ni sur une cime ni sous terre.
                var under = new BlockPos((int)Math.Floor(x), y - 1, (int)Math.Floor(z));
                if (world.Peek(under) is not { } b) break;
                if (!Colossi.Stops(world.Peek, under, b, colossus)) continue;
                if (girth <= 0 ? Room(world, under.X, y, under.Z, colossus)
                    : Footprint(x, z, girth).All(p => Room(world, p.X, y, p.Z, colossus)))
                    return (x, y, z);
            }
        }
        return null;
    }

    /// <summary>Sort une bête prise au piège ; vrai si elle a été déplacée.</summary>
    public static bool Unstick(World world, Creature c)
    {
        if (!Stuck(world, c) || RoomNear(world, c.Species, c.X, c.Y, c.Z) is not { } spot) return false;
        (c.X, c.Y, c.Z) = spot;
        return true;
    }

    /// <summary>Celles qui marchent en ce moment, et qu'on peut donc dégager.</summary>
    private static bool OnFoot(Creature c) =>
        c.Aboard is null && !Creatures.IsLegend(c.Species) && c.Carry <= 0 && c.Called <= 0 && c.Reeling <= 0 &&
        (c.Species == Species.FeeDragon ? c.Anger <= 0 && c.Anim != Anim.Vol : WayOf(c.Species) == Motion.Walk);
}
