using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Canyons.</summary>
public static partial class Creatures
{
    private static CreatureModel[] AmberBeasts() => [LezardCristalModel(), ScorpionAmbreModel(), VautourVoileModel(), BelierRocModel(), VerSablesModel(), FennecEchoModel()];

    private static CreatureModel LezardCristalModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.LezardCristal, "Lézard-cristal", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel ScorpionAmbreModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.ScorpionAmbre, "Scorpion d'ambre", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel VautourVoileModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.VautourVoile, "Vautour-voile", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel BelierRocModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.BelierRoc, "Bélier-roc", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel VerSablesModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.VerSables, "Ver des sables", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel FennecEchoModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.FennecEcho, "Fennec-écho", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }
}
