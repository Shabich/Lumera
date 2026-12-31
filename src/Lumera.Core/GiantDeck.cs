using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Les géants sont solides : la baleine céleste, la tortue-montagne, le golem-montagne et les légendaires. Leurs volumes
/// suivent l'animation ; on marche dessus et ils portent le joueur ; contre un flanc, on est repoussé.
/// La baleine et la tortue sont faites de pavés ; le golem, sculpté en cubes, a ses grilles de cubes.
/// </summary>
public sealed class GiantDeck
{
    /// <summary>Un tronçon de la baleine, en blocs : la tête est vers -Z.</summary>
    internal readonly record struct Slice(float Z0, float Z1, float Half, float Bottom, float Top);

    /// <summary>Un pavé solide d'un membre, au repos, dans le repère de la bête.</summary>
    internal readonly record struct Solid(Limb Limb, Vector3 Center, Quaternion Turn, Vector3 Half);

    /// <summary>Le corps qui ne se tord pas.</summary>
    internal static readonly Slice[] Body =
    [
        new(-24, -21, 5, 2, 7), new(-21, -18, 6.5f, 1, 8), new(-18, -12, 7.5f, 0, 9),
        new(-12, 4, 8, 0, 10), new(4, 11, 6.5f, 1.5f, 9),
    ];

    /// <summary>La demi-hauteur du joueur : on raisonne sur le milieu de son corps.</summary>
    private const float Middle = (float)PlayerBody.BodyHeight / 2;
    /// <summary>On n'est jamais repoussé de plus que ça d'un coup : pas de projection.</summary>
    private const float Push = 1.2f;

    /// <summary>Un pavé posé à un instant donné, élargi de la taille du joueur.</summary>
    private readonly record struct Placed(Limb Limb, Vector3 Center, Vector3 X, Vector3 Y, Vector3 Z, Vector3 Half)
    {
        /// <summary>De combien avancer dans cette direction pour sortir ; négatif si on n'est pas dedans.</summary>
        public float Exit(Vector3 p, Vector3 way)
        {
            var (near, far) = Span(p, way);
            return near < -1e-4f && far > 1e-4f ? far : -1;
        }

        public bool Holds(Vector3 p)
        {
            var d = p - Center;
            return MathF.Abs(Vector3.Dot(d, X)) < Half.X - 1e-3f && MathF.Abs(Vector3.Dot(d, Y)) < Half.Y - 1e-3f &&
                   MathF.Abs(Vector3.Dot(d, Z)) < Half.Z - 1e-3f;
        }

        /// <summary>La partie de la droite p + s·way qui est dans le pavé (vide si Near > Far).</summary>
        public (float Near, float Far) Span(Vector3 p, Vector3 way)
        {
            var d = p - Center;
            float near = float.MinValue, far = float.MaxValue;
            foreach (var (axis, half) in (ReadOnlySpan<(Vector3, float)>)[(X, Half.X), (Y, Half.Y), (Z, Half.Z)])
            {
                float at = Vector3.Dot(d, axis), speed = Vector3.Dot(way, axis);
                if (MathF.Abs(speed) < 1e-6f)
                {
                    if (MathF.Abs(at) >= half - 1e-4f) return (1, -1);
                    continue;
                }
                float a = (-half - at) / speed, b = (half - at) / speed;
                near = MathF.Max(near, MathF.Min(a, b));
                far = MathF.Min(far, MathF.Max(a, b));
            }
            return (near, far);
        }
    }

    private int _id;
    private Limb _limb;
    /// <summary>Le point du membre où l'on se tient, et où il se trouvait dans le monde.</summary>
    private Vector3 _held;
    private double _x, _y, _z, _before = double.MinValue;

    /// <summary>Sur quel géant on se tient (son numéro), ou 0 ; -1 pour son propre compagnon.</summary>
    public int Riding => _id;

    /// <summary>L'instant de l'animation de chaque géant, tel qu'on le voit à l'écran.</summary>
    public Func<Creature, double>? Time { get; set; }

    private double TimeOf(Creature w) => Time?.Invoke(w) ?? 0;

    /// <summary>Ceux sur qui l'on peut marcher.</summary>
    public static bool Walkable(Species s) => s is Species.Baleine or Species.TortueMontagne or Species.GolemMontagne or Species.Dragon || Creatures.IsLegend(s);

    /// <summary>La baleine vole toujours ; les autres suivent leur geste du moment.</summary>
    private static Anim AnimOf(Species s, Anim anim) => s == Species.Baleine ? Anim.Vol : anim;

    /// <summary>Un membre à un instant donné : où part un point de son dessin.</summary>
    internal static Matrix4x4 Move(CreatureModel model, Limb limb, Anim anim, double t, float wake)
    {
        // Les légendaires ont leur réveil en plus du geste du moment.
        var legend = Creatures.IsLegend(model.Species);
        var all = Matrix4x4.Identity;
        for (Limb? l = limb; l is { } now; l = Creatures.Parent(now))
        {
            if (now == Limb.Body) break;
            var pose = legend ? Creatures.LegendPose(model.Species, now, anim, t, wake) : Creatures.Pose(model.Species, now, anim, t);
            var pivot = model.Pivots[now];
            all *= Matrix4x4.CreateTranslation(-pivot) *
                   Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(pose.Yaw, pose.Pitch, pose.Roll)) *
                   Matrix4x4.CreateTranslation(pivot);
        }
        // Le corps entier monte et descend (la tortue qui se couche pour dormir).
        return all * Matrix4x4.CreateTranslation(0, legend ? Creatures.LegendLift(model.Species, anim, t, wake) : Creatures.Lift(model.Species, anim, t), 0);
    }

    /// <summary>Le géant figé à un instant : tout est dans son repère, les pieds du joueur aussi.</summary>
    private interface IPosed
    {
        /// <summary>Le plus haut dessus sous les pieds, entre ces deux hauteurs.</summary>
        bool Floor(Vector3 feet, float lowest, float highest, out float top, out Limb limb);
        /// <summary>De combien bouger pour ne plus être dedans ; null si l'on est dehors.</summary>
        Vector3? Out(Vector3 feet, bool sideways, bool grounded);
        bool Inside(Vector3 feet);
    }

    private static IPosed Pose(CreatureModel model, Anim anim, double t, float wake) =>
        model.Grids.Count > 0 ? new Cubes(model, anim, t) : new Blocks_(model, anim, t, wake);

    private sealed class Blocks_ : IPosed
    {
        private readonly List<Placed> _solids;
        private static readonly Vector3 Up = new(0, Middle, 0);

        public Blocks_(CreatureModel model, Anim anim, double t, float wake)
        {
            _solids = new(model.Solids.Count);
            foreach (var s in model.Solids)
            {
                var move = Move(model, s.Limb, anim, t, wake);
                Vector3 Axis(Vector3 v) => Vector3.TransformNormal(Vector3.Transform(v, s.Turn), move);
                Vector3 x = Axis(Vector3.UnitX), y = Axis(Vector3.UnitY), z = Axis(Vector3.UnitZ);
                static float Room(Vector3 a) => (float)PlayerBody.HalfWidth * MathF.Sqrt(a.X * a.X + a.Z * a.Z) + Middle * MathF.Abs(a.Y);
                _solids.Add(new(s.Limb, Vector3.Transform(s.Center, move), x, y, z, s.Half + new Vector3(Room(x), Room(y), Room(z))));
            }
        }

        public bool Floor(Vector3 feet, float lowest, float highest, out float top, out Limb limb)
        {
            (top, limb) = (float.MinValue, Limb.Body);
            foreach (var s in _solids)
            {
                var (near, far) = s.Span(feet + Up, Vector3.UnitY);
                if (near > far) continue;
                var here = feet.Y + far;
                if (here >= lowest && here <= highest && here > top) (top, limb) = (here, s.Limb);
            }
            return top > float.MinValue && !Inside(new(feet.X, top, feet.Z));
        }

        public bool Inside(Vector3 feet) => _solids.Any(s => s.Holds(feet + Up));

        /// <summary>Le plus court chemin pour sortir de tous les pavés.</summary>
        public Vector3? Out(Vector3 feet, bool sideways, bool grounded)
        {
            var p = feet + Up;
            var inside = _solids.Where(s => s.Holds(p)).ToList();
            if (inside.Count == 0) return null;
            var (best, length) = (Vector3.UnitY, float.MaxValue);
            foreach (var way in inside.SelectMany(s => (Vector3[])[s.X, -s.X, s.Y, -s.Y, s.Z, -s.Z]).Append(Vector3.UnitY))
            {
                // Les pieds sur le sol, on ne sort pas par en dessous : la terre nous y retiendrait.
                if (grounded && way.Y < -0.1f) continue;
                var gone = 0f;
                // En sortant d'un pavé on peut entrer dans le voisin : on continue jusqu'à l'air libre.
                for (var i = 0; i < 40 && gone < length; i++)
                {
                    var at = p + way * gone;
                    var exit = -1f;
                    foreach (var s in _solids)
                        if (s.Holds(at)) { exit = s.Exit(at, way); break; }
                    if (exit < 0) break;
                    gone += exit + 0.002f;
                }
                if (gone < length) (best, length) = (way, gone);
            }
            return best * Math.Min(length, Push);
        }
    }

    /// <summary>Un géant en cubes : on regarde quels cubes le joueur touche.</summary>
    private sealed class Cubes(CreatureModel model, Anim anim, double t) : IPosed
    {
        private readonly (VoxelGrid Grid, Matrix4x4 Back)[] _parts = model.Grids.Select(g =>
        {
            Matrix4x4.Invert(Move(model, g.Limb, anim, t, 1), out var back);
            return (g, back);
        }).ToArray();

        private static readonly float[] Heights = [0.04f, 0.5f, 0.95f, 1.4f, (float)PlayerBody.BodyHeight - 0.04f];
        private static readonly Vector2[] Columns = Footprint();

        private static Vector2[] Footprint()
        {
            var w = (float)PlayerBody.HalfWidth - 0.01f;
            return [new(0, 0), new(-w, -w), new(w, -w), new(-w, w), new(w, w)];
        }

        private bool Solid(Vector3 p, out Limb limb)
        {
            foreach (var (grid, back) in _parts)
                if (grid.Solid(Vector3.Transform(p, back)))
                {
                    limb = grid.Limb;
                    return true;
                }
            limb = Limb.Body;
            return false;
        }

        public bool Floor(Vector3 feet, float lowest, float highest, out float top, out Limb limb)
        {
            (top, limb) = (float.MinValue, Limb.Body);
            const float step = 0.125f;
            foreach (var column in Columns)
            {
                var (x, z) = (feet.X + column.X, feet.Z + column.Y);
                // Plein à hauteur de la plus haute marche : un mur, pas un sol.
                if (Solid(new(x, highest + 0.001f, z), out _)) continue;
                for (var y = highest - step; y >= MathF.Max(lowest - step, top); y -= step)
                {
                    if (!Solid(new(x, y, z), out var hit)) continue;
                    float low = y, high = y + step;
                    for (var i = 0; i < 8; i++)
                    {
                        var mid = (low + high) / 2;
                        if (Solid(new(x, mid, z), out _)) low = mid;
                        else high = mid;
                    }
                    if (high >= lowest && high > top) (top, limb) = (high, hit);
                    break;
                }
            }
            return top > float.MinValue;
        }

        public bool Inside(Vector3 feet)
        {
            foreach (var h in Heights)
            foreach (var column in Columns)
                if (Solid(new(feet.X + column.X, feet.Y + h, feet.Z + column.Y), out _)) return true;
            return false;
        }

        /// <summary>Posé sur un dessus (sideways), on ne sort que par les côtés.</summary>
        public Vector3? Out(Vector3 feet, bool sideways, bool grounded)
        {
            if (!Inside(feet)) return null;
            const float step = 0.1f;
            // Les petits chevauchements d'abord, dans toutes les directions ; par le haut en dernier.
            ReadOnlySpan<Vector3> ways = [Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ, -Vector3.UnitY, Vector3.UnitY];
            var count = sideways ? 4 : 6;
            for (var gone = step; gone <= 24; gone += gone < Push ? step : 0.5f)
                for (var i = 0; i < count; i++)
                    if (!(grounded && ways[i].Y < 0) && !Inside(feet + ways[i] * gone)) return ways[i] * MathF.Min(gone, Push);
            return sideways ? null : Vector3.UnitY * Push;
        }
    }

    /// <summary>Le point des pieds, dans le repère de la bête.</summary>
    private static Vector3 Local(Creature w, double x, double y, double z)
    {
        double dx = x - w.X, dz = z - w.Z, c = Math.Cos(w.Yaw), s = Math.Sin(w.Yaw);
        return new((float)(dx * c - dz * s), (float)(y - w.Y), (float)(dx * s + dz * c));
    }

    private static (double X, double Y, double Z) World(Creature w, Vector3 p)
    {
        double c = Math.Cos(w.Yaw), s = Math.Sin(w.Yaw);
        return (w.X + p.X * c + p.Z * s, w.Y + p.Y, w.Z - p.X * s + p.Z * c);
    }

    /// <summary>
    /// Avant le pas du joueur : on suit la bête, ses virages et le membre qui nous porte. Avec « blockAt »,
    /// les murs du monde l'emportent : on glisse de son dos au lieu d'entrer dans un arbre ou une falaise.
    /// </summary>
    public void Carry(PlayerBody body, IEnumerable<Creature> creatures, Func<BlockPos, Block?>? blockAt = null)
    {
        _before = body.Y;
        if (_id == 0) return;
        // Parti d'un coup (voyage, trajet sur son dos) : on ne le ramène pas.
        if (creatures.FirstOrDefault(c => c.Id == _id) is not { } w ||
            Math.Abs(body.X - _x) + Math.Abs(body.Y - _y) + Math.Abs(body.Z - _z) > 6)
        {
            _id = 0;
            return;
        }
        var model = Creatures.Get(w.Species);
        var now = World(w, Vector3.Transform(_held, Move(model, _limb, AnimOf(w.Species, w.Anim), TimeOf(w), w.Wake)));
        double dx = now.X - _x, dy = now.Y - _y, dz = now.Z - _z;
        if (blockAt is null) (body.X, body.Y, body.Z) = (body.X + dx, body.Y + dy, body.Z + dz);
        else body.Nudge(blockAt, dx, dy, dz);
        _before = body.Y;
    }

    /// <summary>
    /// Après le pas : si les pieds touchent ou traversent un dessus, on s'y pose (les marches d'un bloc
    /// se montent toutes seules) ; et si l'on est dans la bête, on en sort par le plus court.
    /// </summary>
    public void Settle(PlayerBody body, IEnumerable<Creature> creatures, Func<BlockPos, Block?>? blockAt = null)
    {
        _id = 0;
        blockAt ??= _ => Block.Air;
        foreach (var w in creatures)
        {
            if (!Walkable(w.Species)) continue;
            var model = Creatures.Get(w.Species);
            var (reach, low, high) = Bounds(model);
            if (Math.Abs(body.X - w.X) > reach || Math.Abs(body.Z - w.Z) > reach ||
                body.Y - w.Y < low - 6 || body.Y - w.Y > high + 8) continue;
            var t = TimeOf(w);
            var anim = AnimOf(w.Species, w.Anim);
            var posed = Pose(model, anim, t, w.Wake);
            var feet = Local(w, body.X, body.Y, body.Z);
            var landed = false;
            // En vol ou en selle, on ne se pose pas : il faut mettre pied à terre pour marcher.
            if (!body.Flying && body.Mount is null && body.VelocityY <= 0)
            {
                var highest = Math.Max(feet.Y + 1.3f, (float)(_before - w.Y) + 0.05f);
                if (posed.Floor(feet, feet.Y - 0.05f, highest, out var top, out var limb))
                {
                    var there = new Vector3(feet.X, top, feet.Z);
                    body.Land(w.Y + top);
                    Matrix4x4.Invert(Move(model, limb, anim, t, w.Wake), out var back);
                    (_id, _limb, _held, _x, _y, _z) = (w.Id, limb, Vector3.Transform(there, back), body.X, body.Y, body.Z);
                    (feet, landed) = (there, true);
                }
            }
            var grounded = blockAt(new BlockPos((int)Math.Floor(body.X), (int)Math.Floor(body.Y - 0.05), (int)Math.Floor(body.Z))) is { } under &&
                           Blocks.IsSolid(under);
            if (posed.Out(feet, landed, grounded) is not { } push) continue;
            var (tx, ty, tz) = World(w, feet + push);
            double bx = body.X, bz = body.Z;
            body.Nudge(blockAt, tx - body.X, ty - body.Y, tz - body.Z);
            if (landed) { _x += body.X - bx; _z += body.Z - bz; }
            // Poussé vers le haut, on ne continue pas à tomber ; cogné par-dessous, on ne monte plus.
            if (push.Y > 0.001f) body.VelocityY = Math.Max(body.VelocityY, 0);
            if (push.Y < -0.001f) body.VelocityY = Math.Min(body.VelocityY, 0);
        }
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Species, (float, float, float)> Sizes = new();

    /// <summary>Jusqu'où s'étend un géant : autour de son milieu, et de bas en haut.</summary>
    private static (float Reach, float Low, float High) Bounds(CreatureModel model) => Sizes.GetOrAdd(model.Species, _ =>
    {
        float reach = 0, low = 0, high = 0;
        foreach (var t in model.Triangles)
        foreach (var p in (ReadOnlySpan<Vector3>)[t.A, t.B, t.C])
        {
            reach = MathF.Max(reach, MathF.Sqrt(p.X * p.X + p.Z * p.Z));
            (low, high) = (MathF.Min(low, p.Y), MathF.Max(high, p.Y));
        }
        return (reach + 4, low, high);
    });

    /// <summary>Vrai si un joueur aux pieds placés là, dans le repère de la bête, la traverserait.</summary>
    public static bool Inside(Vector3 feet, double t, Species species = Species.Baleine, Anim anim = Anim.Vol, float wake = 0) =>
        Pose(Creatures.Get(species), AnimOf(species, anim), t, wake).Inside(feet);
}
