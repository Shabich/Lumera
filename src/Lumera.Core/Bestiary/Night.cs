using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Grottes et nuit.</summary>
public static partial class Creatures
{
    private static CreatureModel[] NightBeasts() => [ChauveSourisModel(), TaupeGeodeModel(), AraigneeTisseuseModel(), FeuFolletModel(), TortueMontagneModel()];

    private static CreatureModel ChauveSourisModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.ChauveSouris, "Chauve-souris velours", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel TaupeGeodeModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.TaupeGeode, "Taupe-géode", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel AraigneeTisseuseModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.AraigneeTisseuse, "Araignée tisse-lumière", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel FeuFolletModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.FeuFollet, "Feu-follet", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel TortueMontagneModel()
    {
        var m = new Model();
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.5f, 0), At(0.5f, 0.5f, 0.5f), _ => 0x888888);
        return new(Species.TortueMontagne, "Tortue-montagne", "À faire.", 1f, 3f, m.Pivots) { Triangles = m.Tris };
    }
}
