using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Ciel et îles.</summary>
public static partial class Creatures
{
    private static CreatureModel[] HeightsBeasts() => [RaieNuagesModel(), ColibriPrismeModel(), LionAileModel(), BallonneauModel(), PhenixModel()];

    private static CreatureModel RaieNuagesModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.RaieNuages, "Raie des nuages", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel ColibriPrismeModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.ColibriPrisme, "Colibri-prisme", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel LionAileModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.LionAile, "Lion ailé", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel BallonneauModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.Ballonneau, "Ballonneau", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel PhenixModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.Phenix, "Phénix", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }
}
