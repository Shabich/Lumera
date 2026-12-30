namespace Lumera.Core;

/// <summary>Ce que l'on peut faire avec une touche.</summary>
public enum Act { Forward, Back, Left, Right, Jump, Run, Descend, Fly, Bag, Map, Magic, NextGift, Whistle, Dismount, Friends, View, Mark, Drop }

/// <summary>
/// Les touches choisies. Les codes sont ceux de Godot, lus par la position sur le clavier :
/// « W » désigne la touche marquée Z sur un clavier français.
/// </summary>
public sealed class Bindings
{
    private const long Space = 32, Shift = 4194325, Tab = 4194306, Escape = 4194305, F3 = 4194334, F11 = 4194342,
        Enter = 4194309, KeypadEnter = 4194310;

    private static readonly (string Label, long Key)[] Table =
    [
        ("Avancer", 'W'), ("Reculer", 'S'), ("À gauche", 'A'), ("À droite", 'D'), ("Sauter, monter", Space), ("Courir", Shift),
        ("Descendre en vol", 'C'), ("Voler", 'F'), ("Sac et recettes", 'E'), ("Carte", 'M'), ("Magie", 'R'), ("Don suivant", 'T'),
        ("Siffler son compagnon", 'G'), ("Descendre de monture", 'X'), ("Voir les amis", Tab), ("Changer de vue", 'V'),
        ("Poser un repère", 'B'), ("Jeter un objet", 'Q'),
    ];

    private readonly long[] _keys = [.. Table.Select(t => t.Key)];

    public static string Label(Act act) => Table[(int)act].Label;

    public long this[Act act] => _keys[(int)act];

    public Act? Of(long key)
    {
        var i = Array.IndexOf(_keys, key);
        return i < 0 ? null : (Act)i;
    }

    /// <summary>Menu, discussion, plein écran, informations et chiffres de la barre : on ne les prend pas.</summary>
    public static bool Reserved(long key) => key is Escape or Enter or KeypadEnter or F3 or F11 or (>= '1' and <= '9');

    /// <summary>Choisit une touche ; si elle servait déjà, les deux actions échangent.</summary>
    public void Set(Act act, long key)
    {
        if (key <= 0 || Reserved(key)) return;
        if (Of(key) is { } other) _keys[(int)other] = _keys[(int)act];
        _keys[(int)act] = key;
    }

    /// <summary>Seuls les choix différents de l'origine sont gardés.</summary>
    public Dictionary<string, long> Save() => Enum.GetValues<Act>().Where(a => this[a] != Table[(int)a].Key)
        .ToDictionary(a => a.ToString(), a => this[a]);

    public static Bindings Load(IReadOnlyDictionary<string, long>? saved)
    {
        var bindings = new Bindings();
        if (saved is null) return bindings;
        foreach (var (name, key) in saved)
            if (Enum.TryParse<Act>(name, out var act) && Enum.IsDefined(act)) bindings.Set(act, key);
        return bindings;
    }
}
