using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// La baleine céleste est solide : corps, queue et nageoires, qui bougent avec l'animation.
/// On marche dessus et elle porte le joueur ; contre un flanc ou sous une nageoire, on est repoussé.
/// </summary>
public sealed class WhaleDeck
{
    /// <summary>Un tronçon de la baleine, en blocs : la tête est vers -Z.</summary>
    internal readonly record struct Slice(float Z0, float Z1, float Half, float Bottom, float Top);

    /// <summary>Un pavé solide d'un membre, au repos, dans le repère de la baleine.</summary>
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

    /// <summary>Sur quelle baleine on se tient, ou 0.</summary>
    public int Riding => _id;

    /// <summary>L'instant de l'animation de chaque baleine, tel qu'on la voit à l'écran.</summary>
    public Func<Creature, double>? Time { get; set; }

    private double TimeOf(Creature w) => Time?.Invoke(w) ?? 0;

    /// <summary>Un membre à un instant donné : où part un point de son dessin.</summary>
    private static Matrix4x4 Move(CreatureModel model, Limb limb, double t)
    {
        var all = Matrix4x4.Identity;
        for (Limb? l = limb; l is { } now; l = Creatures.Parent(now))
        {
            if (now == Limb.Body) break;
            var pose = Creatures.Pose(Species.Baleine, now, Anim.Vol, t);
            var pivot = model.Pivots[now];
            all *= Matrix4x4.CreateTranslation(-pivot) *
                   Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(pose.Yaw, pose.Pitch, pose.Roll)) *
                   Matrix4x4.CreateTranslation(pivot);
        }
        return all;
    }

    private static List<Placed> Place(double t)
    {
        var model = Creatures.Get(Species.Baleine);
        var placed = new List<Placed>(model.Solids.Count);
        foreach (var s in model.Solids)
        {
            var move = Move(model, s.Limb, t);
            Vector3 Axis(Vector3 v) => Vector3.TransformNormal(Vector3.Transform(v, s.Turn), move);
            Vector3 x = Axis(Vector3.UnitX), y = Axis(Vector3.UnitY), z = Axis(Vector3.UnitZ);
            static float Room(Vector3 a) => (float)PlayerBody.HalfWidth * MathF.Sqrt(a.X * a.X + a.Z * a.Z) + Middle * MathF.Abs(a.Y);
            placed.Add(new(s.Limb, Vector3.Transform(s.Center, move), x, y, z, s.Half + new Vector3(Room(x), Room(y), Room(z))));
        }
        return placed;
    }

    /// <summary>Le point des pieds, dans le repère de la baleine.</summary>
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

    /// <summary>Avant le pas du joueur : on suit la baleine, ses virages et le membre qui nous porte.</summary>
    public void Carry(PlayerBody body, IEnumerable<Creature> creatures)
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
        var now = World(w, Vector3.Transform(_held, Move(Creatures.Get(Species.Baleine), _limb, TimeOf(w))));
        body.X += now.X - _x;
        body.Y += now.Y - _y;
        body.Z += now.Z - _z;
        _before = body.Y;
    }

    /// <summary>
    /// Après le pas : si les pieds touchent ou traversent un dessus, on s'y pose ;
    /// sinon, et si l'on est dans la baleine, on en sort par le plus court.
    /// </summary>
    public void Settle(PlayerBody body, IEnumerable<Creature> creatures, Func<BlockPos, Block?>? blockAt = null)
    {
        _id = 0;
        foreach (var w in creatures)
        {
            if (w.Species != Species.Baleine || Math.Abs(body.X - w.X) > 40 || Math.Abs(body.Z - w.Z) > 40 ||
                Math.Abs(body.Y - w.Y) > 25) continue;
            var t = TimeOf(w);
            var solids = Place(t);
            var feet = Local(w, body.X, body.Y, body.Z);
            var up = new Vector3(0, Middle, 0);
            // En vol ou en selle, on ne se pose pas : il faut mettre pied à terre pour marcher.
            if (!body.Flying && body.Mount is null && body.VelocityY <= 0)
            {
                var highest = Math.Max(feet.Y + 1.3f, (float)(_before - w.Y) + 0.05f);
                var found = float.MinValue;
                var limb = Limb.Body;
                foreach (var s in solids)
                {
                    var (near, far) = s.Span(feet + up, Vector3.UnitY);
                    if (near > far) continue;
                    var top = feet.Y + far;
                    if (top >= feet.Y - 0.05f && top <= highest && top > found) (found, limb) = (top, s.Limb);
                }
                var there = new Vector3(feet.X, found, feet.Z);
                if (found > float.MinValue && !solids.Any(s => s.Holds(there + up)))
                {
                    body.Land(w.Y + found);
                    Matrix4x4.Invert(Move(Creatures.Get(Species.Baleine), limb, t), out var back);
                    (_id, _limb, _held, _x, _y, _z) = (w.Id, limb, Vector3.Transform(there, back), body.X, body.Y, body.Z);
                    return;
                }
            }
            if (Out(solids, feet + up) is not { } push) continue;
            var (tx, ty, tz) = World(w, feet + push);
            body.Nudge(blockAt ?? (_ => Block.Air), tx - body.X, ty - body.Y, tz - body.Z);
            // Poussé vers le haut, on ne continue pas à tomber ; cogné par-dessous, on ne monte plus.
            if (push.Y > 0.001f) body.VelocityY = Math.Max(body.VelocityY, 0);
            if (push.Y < -0.001f) body.VelocityY = Math.Min(body.VelocityY, 0);
        }
    }

    /// <summary>Le plus court chemin pour sortir de tous les pavés, ou null si l'on est dehors.</summary>
    private static Vector3? Out(List<Placed> solids, Vector3 p)
    {
        var inside = solids.Where(s => s.Holds(p)).ToList();
        if (inside.Count == 0) return null;
        var (best, length) = (Vector3.UnitY, float.MaxValue);
        foreach (var way in inside.SelectMany(s => (Vector3[])[s.X, -s.X, s.Y, -s.Y, s.Z, -s.Z]).Append(Vector3.UnitY))
        {
            var gone = 0f;
            // En sortant d'un pavé on peut entrer dans le voisin : on continue jusqu'à l'air libre.
            for (var i = 0; i < 40 && gone < length; i++)
            {
                var at = p + way * gone;
                var exit = -1f;
                foreach (var s in solids)
                    if (s.Holds(at)) { exit = s.Exit(at, way); break; }
                if (exit < 0) break;
                gone += exit + 0.002f;
            }
            if (gone < length) (best, length) = (way, gone);
        }
        return best * Math.Min(length, Push);
    }

    /// <summary>Vrai si un joueur aux pieds placés là, dans le repère de la baleine, la traverserait.</summary>
    public static bool Inside(Vector3 feet, double t)
    {
        var middle = feet + new Vector3(0, Middle, 0);
        return Place(t).Any(s => s.Holds(middle));
    }
}
