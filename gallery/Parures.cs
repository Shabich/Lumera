using Lumera.Core;

/// <summary>Les armures et parures montrées en 3D, portées par un veilleur, et les tenues complètes.</summary>
internal static class Parures
{
    /// <summary>Ce que porte le veilleur pour montrer cet objet seul ; null si l'objet ne se porte pas.</summary>
    public static Worn? Of(int item) =>
        Gear.Families.Concat(Gear.Armors).Any(f => f.Contains(item)) ? Worn.Of(Gear.Of([item])) : null;

    /// <summary>La vignette s'approche de la pièce : hauteurs du bas et du haut, et côté regardé (la cape, de dos).</summary>
    private static (float[] Focus, double Angle) Framing(Worn w) =>
        w is { Cape: > 0, Chest: 0 } ? ([0.1f, 1.9f], 0.55)
        : w.Code == w.Helmet ? ([1.3f, 2.05f], 2.55)
        : w.Legs == 0 && w.Boots > 0 ? ([-0.04f, 0.6f], 2.2)
        : w.Chest == 0 && w.Legs > 0 ? ([0f, 1.05f], 2.55)
        : w.Legs == 0 && w.Talisman > 0 ? ([0.8f, 1.8f], 2.8)
        : w.Legs == 0 ? ([0.68f, 1.6f], 2.55)
        : ([0f, 2.05f], 2.55);

    /// <param name="sac">L'adresse de l'icône du sac ; null pour une tenue complète.</param>
    public static object Card(string id, string name, string role, Worn worn, string? sac = null)
    {
        var (focus, angle) = Framing(worn);
        return new
        {
            id, kind = "Armures et parures", name, role, version = GameInfo.Version, shape = "Creature",
            top = "", side = "", bottom = "", older = Array.Empty<object>(),
            species = nameof(Species.Veilleur), sac, variant = 0, porte = worn.Code, focus, angle, before = (string?)null,
        };
    }

    public static IEnumerable<object> Sets() => Outfits.Sets.Select((s, i) => Card($"parure:{i + 1}", $"Tenue complète {s.Name}",
        "Casque, plastron, jambières, bottes, cape et talisman portés ensemble. Dans la fiche : glisse pour tourner, et choisis l'animation (Marche, Fuite = course, Vol = vol plané).",
        s.Worn));
}
