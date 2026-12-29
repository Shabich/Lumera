using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Pics et brume.</summary>
public static partial class Creatures
{
    private static CreatureModel[] SummitsBeasts() => [YetiDouxModel(), ChevreNuageModel(), AigleTonnerreModel(), LoupGivreModel(), SalamandreBrumeModel()];

    private static CreatureModel YetiDouxModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.YetiDoux, "Yéti doux", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel ChevreNuageModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.ChevreNuage, "Chèvre-nuage", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel AigleTonnerreModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.AigleTonnerre, "Aigle-tonnerre", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel LoupGivreModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.LoupGivre, "Loup de givre", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel SalamandreBrumeModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.SalamandreBrume, "Salamandre de brume", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }
}
