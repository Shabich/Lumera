namespace Lumera.Core;

/// <summary>Les appareils d'écho : des cristaux qui chantent et se répondent sans fil.</summary>
public enum Echo { Bourgeon, Mousse, Veilleuse, Corolle, Clochette, Oreille, Souffle, Tisseur, Relais, Pont }

/// <summary>Un bloc que la résonance vient de changer.</summary>
public readonly record struct EchoChange(BlockPos At, Block Was, Block Now);

/// <summary>
/// La résonance. Chaque appareil est accordé sur une des trois couleurs du réseau (turquoise, violet, bleu).
/// Quand une source chante, tous les appareils de sa couleur à moins de <see cref="Range"/> blocs répondent.
/// Tout est dans le numéro du bloc (couleur, réveillé ou non, réglage) : rien de plus à sauvegarder.
/// </summary>
public static class Resonance
{
    public const int Range = 12, BridgeLength = 12, LiftHeight = 10, Colors = 3;

    public static readonly string[] ColorNames = ["turquoise", "violet", "bleu"];

    private const int Kinds = (int)Echo.Pont + 1;

    /// <summary>Réglages en plus de la couleur : les quatre sens du tisseur, le relais qui inverse.</summary>
    private static int Modes(Echo kind) => kind switch { Echo.Tisseur => 4, Echo.Relais => 2, _ => 1 };

    private static int States(Echo kind) => kind == Echo.Pont ? 1 : 2;

    private static readonly Block[] Firsts =
    [
        Block.BourgeonChantant, Block.MousseEcho, Block.FleurVeilleuse, Block.CorolleEcho, Block.ClochetteEcho,
        Block.OreilleEcho, Block.SouffleEcho, Block.TisseurDePont, Block.RelaisEcho, Block.PontDeLumiere,
    ];

    public static Block First(Echo kind) => Firsts[(int)kind];
    private static int Count(Echo kind) => Modes(kind) * Colors * States(kind);
    /// <summary>Les numéros réservés à la résonance : de <see cref="FirstId"/> à <see cref="EndId"/> exclu.</summary>
    public const int FirstId = (int)Block.BourgeonChantant, EndId = (int)Block.PontDeLumiere + Colors;

    public static bool Is(Block b) => (int)b >= FirstId && (int)b < EndId;

    public static Block Of(Echo kind, int color, bool on = false, int mode = 0) =>
        (Block)((int)First(kind) + (mode * Colors + color) * States(kind) + (on ? 1 : 0));

    public static (Echo Kind, int Color, bool On, int Mode) Read(Block b)
    {
        var kind = (Echo)(Kinds - 1);
        while ((int)b < (int)First(kind)) kind--;
        var index = (int)b - (int)First(kind);
        var states = States(kind);
        return (kind, index / states % Colors, index % states == 1, index / states / Colors);
    }

    /// <summary>La couleur suivante : turquoise, violet, bleu, puis on recommence.</summary>
    public static Block Retune(Block b)
    {
        var (kind, color, on, mode) = Read(b);
        return Of(kind, (color + 1) % Colors, on, mode);
    }

    /// <summary>Le geste propre à l'appareil : le bourgeon s'ouvre, le relais se met à l'envers.</summary>
    public static Block? Touched(Block b)
    {
        var (kind, color, on, mode) = Read(b);
        return kind switch
        {
            Echo.Bourgeon => Of(kind, color, !on),
            Echo.Relais => Of(kind, color, on, 1 - mode),
            _ => null,
        };
    }

    /// <summary>Le tisseur jette son pont droit devant celui qui le pose.</summary>
    public static Block Oriented(Block item, double yaw)
    {
        if (item != Block.TisseurDePont) return item;
        double x = -Math.Sin(yaw), z = -Math.Cos(yaw);
        var side = Math.Abs(x) > Math.Abs(z) ? x > 0 ? 1 : 3 : z > 0 ? 2 : 0;
        return Of(Echo.Tisseur, 0, false, side);
    }

    /// <summary>Nord, est, sud, ouest.</summary>
    private static readonly (int X, int Z)[] Ways = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    /// <summary>Vrai si un souffle éveillé, sous ces pieds, porte vers le haut.</summary>
    public static bool Lifts(Func<BlockPos, Block?> blockAt, double x, double y, double z)
    {
        int bx = (int)Math.Floor(x), by = (int)Math.Floor(y), bz = (int)Math.Floor(z);
        for (var i = 0; i <= LiftHeight; i++)
        {
            if (blockAt(new BlockPos(bx, by - i, bz)) is not { } block) return false;
            if (Is(block) && Read(block) is (Echo.Souffle, _, true, _)) return true;
            if (Blocks.IsSolid(block)) return false;
        }
        return false;
    }

    /// <summary>
    /// Un battement, chez l'hôte ou seul : les sources chantent, les autres répondent.
    /// <paramref name="players"/> dit autour d'où chercher ; <paramref name="bodies"/> pèse sur la mousse.
    /// </summary>
    public static List<EchoChange> Tick(World world, IReadOnlyList<(double X, double Y, double Z)> players,
        IReadOnlyList<(double X, double Y, double Z)> bodies, bool night)
    {
        const int Scan = 4;
        var near = new HashSet<ChunkPos>();
        var found = new Dictionary<BlockPos, Block>();
        foreach (var p in players)
        {
            var here = ChunkPos.Of((int)Math.Floor(p.X), (int)Math.Floor(p.Z));
            for (var dz = -Scan; dz <= Scan; dz++)
            for (var dx = -Scan; dx <= Scan; dx++)
            {
                var pos = new ChunkPos(here.X + dx, here.Z + dz);
                // Au bord, on n'entend que les appareils ; les ponts y sont laissés tranquilles.
                if (Math.Abs(dx) < Scan && Math.Abs(dz) < Scan) near.Add(pos);
                if (!world.TryGet(pos, out var chunk)) continue;
                foreach (var (x, y, z, block) in chunk.Echoes())
                    found[new BlockPos(pos.X * 16 + x, y, pos.Z * 16 + z)] = block;
            }
        }

        var changes = new List<EchoChange>();
        if (found.Count == 0) return changes;

        var next = new Dictionary<BlockPos, Block>(found);
        var singers = new List<(BlockPos At, int Color)>();

        // Les sources d'abord : ce qu'elles font dépend du monde, pas des autres cristaux.
        foreach (var (at, block) in found)
        {
            var (kind, color, on, mode) = Read(block);
            if (kind == Echo.Mousse) on = bodies.Any(b => Stands(b, at));
            else if (kind == Echo.Veilleuse) on = night;
            else if (kind != Echo.Bourgeon)
            {
                // Le relais chante la couleur suivante, avec un battement de retard.
                if (kind == Echo.Relais && on) singers.Add((at, (color + 1) % Colors));
                continue;
            }
            next[at] = Of(kind, color, on, mode);
            if (on) singers.Add((at, color));
        }

        foreach (var (at, block) in found)
        {
            var (kind, color, _, mode) = Read(block);
            if (kind is Echo.Bourgeon or Echo.Mousse or Echo.Veilleuse or Echo.Pont) continue;
            var heard = singers.Any(s => s.Color == color && s.At != at && Close(s.At, at));
            next[at] = Of(kind, color, kind == Echo.Relais ? heard ^ (mode == 1) : heard, mode);
        }

        foreach (var (at, now) in next)
        {
            var was = found[at];
            if (was == now) continue;
            Put(world, changes, at, was, now);
            if (Read(now).Kind == Echo.Oreille) Hear(world, changes, at, Read(now).On, bodies);
        }

        Weave(world, changes, found, next, near);
        return changes;
    }

    private static void Put(World world, List<EchoChange> changes, BlockPos at, Block was, Block now)
    {
        // Sans dater le chunk : un changement automatique ne doit pas l'emporter, à la fusion,
        // sur ce qu'un ami a construit (comme les cultures qui poussent).
        if (world.ApplyRemote(at, now, 0)) changes.Add(new(at, was, now));
    }

    private static bool Close(BlockPos a, BlockPos b)
    {
        int x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
        return x * x + y * y + z * z <= Range * Range;
    }

    private static bool Stands((double X, double Y, double Z) body, BlockPos at) =>
        (int)Math.Floor(body.X) == at.X && (int)Math.Floor(body.Z) == at.Z && (int)Math.Floor(body.Y + 0.2) == at.Y;

    /// <summary>L'oreille ouvre ce qui la touche quand elle entend, et le referme quand le chant cesse.</summary>
    private static void Hear(World world, List<EchoChange> changes, BlockPos ear, bool open,
        IReadOnlyList<(double X, double Y, double Z)> bodies)
    {
        ReadOnlySpan<(int X, int Y, int Z)> around = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];
        void Swing(BlockPos at, Block block)
        {
            if (Kit.SwingOf(block, 0) is { } swing && (block == swing.Closed) == open)
                Put(world, changes, at, block, open ? swing.Open : swing.Closed);
        }
        foreach (var (dx, dy, dz) in around)
        {
            var at = ear.Offset(dx, dy, dz);
            if (world.Peek(at) is not { } block) continue;
            // On ne referme rien sur quelqu'un.
            if (!open && bodies.Any(b => (int)Math.Floor(b.X) == at.X && (int)Math.Floor(b.Z) == at.Z &&
                    b.Y < at.Y + 1 && b.Y + PlayerBody.EyeHeight > at.Y)) continue;
            if (Rules.IsDoor(block))
            {
                var wanted = open ? Block.PorteOuverte : Block.PorteFermee;
                foreach (var half in (BlockPos[])[at, at.Offset(0, 1, 0), at.Offset(0, -1, 0)])
                    if (world.Peek(half) is { } other && Rules.IsDoor(other) && other != wanted)
                        Put(world, changes, half, other, wanted);
            }
            else
            {
                Swing(at, block);
                // Une porte du catalogue : son autre moitié suit.
                if (Kit.DoorHalf(block) is { } dy2 && world.Peek(at.Offset(0, dy2, 0)) is { } rest && Kit.DoorHalf(rest) == -dy2)
                    Swing(at.Offset(0, dy2, 0), rest);
            }
        }
    }

    /// <summary>Tend les ponts des tisseurs éveillés et retire ceux que plus rien ne tient.</summary>
    private static void Weave(World world, List<EchoChange> changes, Dictionary<BlockPos, Block> found,
        Dictionary<BlockPos, Block> next, HashSet<ChunkPos> near)
    {
        var wanted = new Dictionary<BlockPos, Block>();
        foreach (var (at, block) in next.OrderBy(p => p.Key.X).ThenBy(p => p.Key.Z).ThenBy(p => p.Key.Y))
        {
            var (kind, color, on, side) = Read(block);
            if (kind != Echo.Tisseur || !on) continue;
            var (dx, dz) = Ways[side];
            var started = false;
            for (var i = 1; i <= BridgeLength; i++)
            {
                // Au niveau du sol sur lequel le tisseur est posé.
                var cell = at.Offset(dx * i, -1, dz * i);
                if (world.Peek(cell) is not { } there) break;
                var free = there == Block.Air || Is(there) && Read(there).Kind == Echo.Pont;
                if (!free)
                {
                    if (started) break;
                    continue;
                }
                started = true;
                wanted.TryAdd(cell, Of(Echo.Pont, color));
            }
        }

        foreach (var (at, block) in found)
            if (Read(block).Kind == Echo.Pont && !wanted.ContainsKey(at) && near.Contains(at.Chunk))
                Put(world, changes, at, block, Block.Air);
        foreach (var (at, bridge) in wanted)
            if (world.Peek(at) is { } there && there != bridge)
                Put(world, changes, at, there, bridge);
    }

    // ---- Les blocs eux-mêmes ----

    private static Box B(int x0, int y0, int z0, int x1, int y1, int z1, bool gem = false) =>
        new(x0 / 16f, y0 / 16f, z0 / 16f, x1 / 16f, y1 / 16f, z1 / 16f, gem ? 1 : 0);

    private static Box G(int x0, int y0, int z0, int x1, int y1, int z1) => B(x0, y0, z0, x1, y1, z1, true);

    private static Box[] Turned(Box[] boxes, int quarters)
    {
        for (var i = 0; i < quarters; i++)
            boxes = [.. boxes.Select(b => new Box(1 - b.Z1, b.Y0, b.X0, 1 - b.Z0, b.Y1, b.X1, b.Tile))];
        return boxes;
    }

    /// <summary>La forme : endormi, les pétales sont serrés ; éveillé, ils s'ouvrent.</summary>
    private static Box[] ShapeOf(Echo kind, bool on, int mode) => kind switch
    {
        // Un bourgeon sur sa tige, qui éclot en quatre pétales.
        Echo.Bourgeon => on
            ? [B(7, 0, 7, 9, 7, 9), G(6, 7, 6, 10, 11, 10), B(2, 6, 6, 6, 8, 10), B(10, 6, 6, 14, 8, 10), B(6, 6, 2, 10, 8, 6), B(6, 6, 10, 10, 8, 14)]
            : [B(7, 0, 7, 9, 7, 9), B(5, 6, 5, 11, 11, 11), G(6, 11, 6, 10, 13, 10)],
        // Un coussin de mousse semé d'éclats, qui s'écrase sous le pas.
        Echo.Mousse => on
            ? [B(1, 0, 1, 15, 1, 15), G(3, 1, 3, 6, 2, 6), G(10, 1, 4, 12, 2, 6), G(7, 1, 7, 10, 2, 10), G(4, 1, 11, 6, 2, 13), G(11, 1, 10, 13, 2, 12)]
            : [B(1, 0, 1, 15, 2, 15), G(3, 2, 3, 5, 3, 5), G(11, 2, 5, 12, 3, 6), G(7, 2, 8, 9, 3, 10), G(4, 2, 11, 5, 3, 12)],
        // Une fleur de nuit : fermée en fuseau le jour, étalée la nuit.
        Echo.Veilleuse => on
            ? [B(7, 0, 7, 9, 8, 9), G(6, 8, 6, 10, 10, 10), B(1, 8, 5, 6, 9, 11), B(10, 8, 5, 15, 9, 11), B(5, 8, 1, 11, 9, 6), B(5, 8, 10, 11, 9, 15)]
            : [B(7, 0, 7, 9, 8, 9), B(6, 8, 6, 10, 13, 10), G(7, 13, 7, 9, 15, 9)],
        // Une lampe en corolle : un cœur de cristal tenu par quatre sépales.
        Echo.Corolle =>
            [B(4, 0, 4, 12, 3, 12), G(5, 3, 5, 11, 12, 11), G(6, 12, 6, 10, on ? 16 : 13, 10),
             B(3, 3, 3, 5, on ? 7 : 11, 5), B(11, 3, 3, 13, on ? 7 : 11, 5), B(3, 3, 11, 5, on ? 7 : 11, 13), B(11, 3, 11, 13, on ? 7 : 11, 13)],
        // Une clochette pendue à sa potence de bois.
        Echo.Clochette =>
            [B(1, 0, 7, 3, 15, 9), B(13, 0, 7, 15, 15, 9), B(1, 13, 7, 15, 15, 9), B(7, 11, 7, 9, 13, 9),
             G(6, 9, 6, 10, 11, 10), G(5, 5, 5, 11, 9, 11), G(4, 4, 4, 12, 5, 12), B(7, on ? 1 : 2, on ? 9 : 7, 9, 4, on ? 11 : 9)],
        // Une conque posée sur un socle, tournée vers le ciel.
        Echo.Oreille =>
            [B(3, 0, 3, 13, 4, 13), B(2, 4, 2, 4, 11, 14), B(12, 4, 2, 14, 11, 14), B(4, 4, 2, 12, 11, 4), B(4, 4, 12, 12, 11, 14),
             G(6, 4, 6, 10, on ? 13 : 7, 10)],
        // Une vasque qui souffle : des volutes s'élèvent quand elle chante.
        Echo.Souffle => on
            ? [B(1, 0, 1, 15, 3, 15), G(4, 3, 4, 12, 4, 12), G(3, 6, 7, 5, 8, 9), G(10, 9, 5, 12, 11, 7), G(7, 12, 10, 9, 14, 12), G(5, 14, 4, 7, 16, 6)]
            : [B(1, 0, 1, 15, 3, 15), G(4, 3, 4, 12, 4, 12)],
        // Un métier à tisser la lumière : deux montants, la navette, et la pointe vers où part le pont.
        Echo.Tisseur => Turned(
            [B(1, 0, 6, 4, 12, 10), B(12, 0, 6, 15, 12, 10), B(4, 0, 6, 12, 3, 10), G(4, on ? 9 : 5, 7, 12, on ? 11 : 7, 9),
             G(6, 3, 1, 10, 5, 6), G(7, 3, 0, 9, 5, 1)], mode),
        // Une pierre levée et son cristal ; à l'envers, le cristal pend sous une arche.
        Echo.Relais => mode == 0
            ? [B(3, 0, 3, 13, 3, 13), B(5, 3, 5, 11, 8, 11), G(6, 8, 6, 10, 13, 10), G(7, 13, 7, 9, on ? 16 : 14, 9)]
            : [B(3, 0, 3, 13, 3, 13), B(3, 3, 6, 5, 16, 10), B(11, 3, 6, 13, 16, 10), B(5, 14, 6, 11, 16, 10), G(6, 9, 6, 10, 14, 10), G(7, on ? 5 : 7, 7, 9, 9, 9)],
        _ => [G(0, 13, 0, 16, 16, 16)],
    };

    private static (string Name, string Role) Label(Echo kind) => kind switch
    {
        Echo.Bourgeon => ("Bourgeon chantant", "Clic droit : il s'ouvre et chante, ou se referme."),
        Echo.Mousse => ("Mousse-écho", "Chante tant que quelqu'un marche dessus, joueur ou bête."),
        Echo.Veilleuse => ("Fleur-veilleuse", "Chante toute la nuit, se tait au matin."),
        Echo.Corolle => ("Corolle d'écho", "S'illumine quand elle entend sa couleur."),
        Echo.Clochette => ("Clochette d'écho", "Tinte quand le chant arrive : la hauteur où tu la poses donne la note."),
        Echo.Oreille => ("Oreille de cristal", "Ouvre les portes, trappes, volets et portillons qui la touchent."),
        Echo.Souffle => ("Vasque à souffle", "Éveillée, son souffle te porte vers le haut."),
        Echo.Tisseur => ("Tisseur de pont", "Au bord du vide, éveillé, il tend un pont de lumière devant lui."),
        Echo.Relais => ("Relais d'écho", "Entend une couleur et chante la suivante. Clic droit : il inverse."),
        _ => ("Pont de lumière", "Tissé par un tisseur ; disparaît quand le chant cesse."),
    };

    private static Tile Gem(Echo kind, int color, bool on) =>
        kind == Echo.Pont ? Tile.PontTurquoise + color : (on ? Tile.EchoTurquoise : Tile.EchoTurquoiseEteint) + color;

    private static Tile Body(Echo kind) => kind switch
    {
        Echo.Bourgeon or Echo.Veilleuse => Tile.HerbeDessus,
        Echo.Mousse => Tile.Mousse,
        Echo.Clochette or Echo.Oreille or Echo.Tisseur => Tile.Planches,
        _ => Tile.PierreSculptee,
    };

    private static int LightOf(Echo kind, bool on) =>
        kind == Echo.Pont ? 7 : !on ? 0 : kind == Echo.Corolle ? 14 : 5;

    /// <summary>Tous les états de tous les appareils ; l'objet en main est le premier de chacun.</summary>
    internal static IEnumerable<BlockInfo> Build()
    {
        foreach (var kind in Enum.GetValues<Echo>())
        {
            var (name, role) = Label(kind);
            for (var i = 0; i < Count(kind); i++)
            {
                var id = (Block)((int)First(kind) + i);
                var states = States(kind);
                var (color, on, mode) = (i / states % Colors, i % states == 1, i / states / Colors);
                var body = Body(kind);
                var bridge = kind == Echo.Pont;
                yield return new BlockInfo(id, name, role, Shape.Boxes,
                    kind is not (Echo.Mousse or Echo.Bourgeon or Echo.Veilleuse), false, !bridge,
                    bridge ? Gem(kind, color, on) : body, bridge ? Gem(kind, color, on) : body, bridge ? Gem(kind, color, on) : body)
                {
                    Shapes = ShapeOf(kind, on, mode),
                    Extra = [Gem(kind, color, on)],
                    Item = bridge ? id : First(kind),
                    Light = LightOf(kind, on),
                };
            }
        }
    }
}
