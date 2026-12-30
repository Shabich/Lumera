namespace Lumera.Core;

/// <summary>Comment une monture se déplace.</summary>
public enum MountWay { Pied, Vol, Nage }

/// <summary>
/// La selle d'une monture : hauteur du cavalier au-dessus des pieds de la bête, façon d'avancer, et de
/// combien il est assis en avant du milieu (Ahead).
/// </summary>
public sealed record Saddle(double Height, MountWay Way, double Ahead = 0);

/// <summary>
/// Les montures et leurs selles (hauteurs mesurées sur les modèles).
/// </summary>
public static class Saddles
{
    public static readonly IReadOnlyDictionary<Species, Saddle> All = new Dictionary<Species, Saddle>
    {
        [Species.FeeDragon] = new(2.8, MountWay.Vol),
        [Species.Drake] = new(0.9, MountWay.Pied),
        [Species.Orque] = new(0.9, MountWay.Nage),
        [Species.Basilic] = new(0.9, MountWay.Pied),
        [Species.LionAile] = new(1.2, MountWay.Vol),
        [Species.RaieNuages] = new(0.8, MountWay.Vol),
        [Species.AigleTonnerre] = new(1.3, MountWay.Vol),
        [Species.CerfCerisier] = new(1.25, MountWay.Pied),
        [Species.OursRuche] = new(1.45, MountWay.Pied),
        [Species.LoupGivre] = new(1.2, MountWay.Pied),
        [Species.BelierRoc] = new(1.2, MountWay.Pied),
        [Species.PanthereLiane] = new(0.9, MountWay.Pied),
        [Species.TortueMarine] = new(0.95, MountWay.Nage),
        [Species.RaieManteau] = new(0.55, MountWay.Nage),
        [Species.DauphinComete] = new(1.3, MountWay.Nage),
        [Species.HomardForteresse] = new(1.7, MountWay.Nage),
        // Assis à l'avant de la carapace, devant la montagne.
        [Species.TortueMontagne] = new(7.2, MountWay.Pied, 3.6),
    };

    public static bool Flies(Species? mount) => mount is { } s && All.TryGetValue(s, out var saddle) && saddle.Way == MountWay.Vol;
    public static bool Swims(Species? mount) => mount is { } s && All.TryGetValue(s, out var saddle) && saddle.Way == MountWay.Nage;

    public static double Ahead(Species? mount) => mount is { } s && All.TryGetValue(s, out var saddle) ? saddle.Ahead : 0;

    public static double Height(Species? mount) => mount is { } s && All.TryGetValue(s, out var saddle) ? saddle.Height : 0.9;
}
