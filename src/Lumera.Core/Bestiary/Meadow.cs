using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Prés et forêts.</summary>
public static partial class Creatures
{
    private static CreatureModel[] MeadowBeasts() => [MousseronModel(), RenardBraiseModel(), HibouEcorceModel(), LievrePissenlitModel(), OursRucheModel(), CerfCerisierModel(), EcureuilPlaneurModel(), PapillonVitrailModel()];

    private static CreatureModel MousseronModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.Mousseron, "Mousseron", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel RenardBraiseModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.RenardBraise, "Renard-braise", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel HibouEcorceModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.HibouEcorce, "Hibou-écorce", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel LievrePissenlitModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.LievrePissenlit, "Lièvre-pissenlit", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel OursRucheModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.OursRuche, "Ours-ruche", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel CerfCerisierModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.CerfCerisier, "Cerf-cerisier", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel EcureuilPlaneurModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.EcureuilPlaneur, "Écureuil-planeur", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel PapillonVitrailModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.PapillonVitrail, "Papillon-vitrail", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }
}
