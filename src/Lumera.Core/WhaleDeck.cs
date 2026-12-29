namespace Lumera.Core;

/// <summary>Marcher sur le dos d'une baleine céleste : elle porte le joueur dans ses virages.</summary>
public sealed class WhaleDeck
{
    /// <summary>Un tronçon de la baleine, en blocs : la tête est vers -Z.</summary>
    internal readonly record struct Slice(float Z0, float Z1, float Half, float Bottom, float Top);

    /// <summary>Le corps qui ne se tord pas : c'est aussi le sol sur lequel on marche.</summary>
    internal static readonly Slice[] Body =
    [
        new(-24, -21, 5, 2, 7), new(-21, -18, 6.5f, 1, 8), new(-18, -12, 7.5f, 0, 9),
        new(-12, 4, 8, 0, 10), new(4, 11, 6.5f, 1.5f, 9),
    ];

    private int _id;
    private double _x, _y, _z;
    private float _yaw;

    /// <summary>Sur quelle baleine on se tient, ou 0.</summary>
    public int Riding => _id;

    /// <summary>La hauteur du dos sous ce point (dans le repère de la baleine), ou null au-delà.</summary>
    public static double? Top(double x, double z)
    {
        foreach (var s in Body)
            if (z >= s.Z0 && z < s.Z1 && Math.Abs(x) <= s.Half - 0.6) return s.Top;
        return null;
    }

    private static (double X, double Z) Local(Creature w, double x, double z)
    {
        double dx = x - w.X, dz = z - w.Z, c = Math.Cos(w.Yaw), s = Math.Sin(w.Yaw);
        return (dx * c - dz * s, dx * s + dz * c);
    }

    /// <summary>Avant le pas du joueur : on suit le déplacement et le virage de la baleine.</summary>
    public void Carry(PlayerBody body, IEnumerable<Creature> creatures)
    {
        if (_id == 0) return;
        if (creatures.FirstOrDefault(c => c.Id == _id) is not { } w)
        {
            _id = 0;
            return;
        }
        double dx = body.X - _x, dz = body.Z - _z, c0 = Math.Cos(_yaw), s0 = Math.Sin(_yaw);
        double lx = dx * c0 - dz * s0, lz = dx * s0 + dz * c0, c1 = Math.Cos(w.Yaw), s1 = Math.Sin(w.Yaw);
        body.X = w.X + lx * c1 + lz * s1;
        body.Z = w.Z - lx * s1 + lz * c1;
        body.Y += w.Y - _y;
    }

    /// <summary>Après le pas : si les pieds touchent ou traversent le dos, on s'y pose.</summary>
    public void Settle(PlayerBody body, IEnumerable<Creature> creatures)
    {
        _id = 0;
        if (body.Mount is not null || body.VelocityY > 0) return;
        foreach (var w in creatures)
        {
            if (w.Species != Species.Baleine) continue;
            var (lx, lz) = Local(w, body.X, body.Z);
            if (Top(lx, lz) is not { } top) continue;
            var deck = w.Y + top;
            if (body.Y > deck + 0.05 || body.Y < deck - 1.3) continue;
            // En vol, on passe à travers ; il faut se poser (double espace) pour marcher.
            if (body.Flying) continue;
            body.Land(deck);
            (_id, _x, _y, _z, _yaw) = (w.Id, w.X, w.Y, w.Z, w.Yaw);
            return;
        }
    }
}
