using System.Text.Json;

namespace Lumera.Core;

public enum Gift { Pousse, Apesanteur, Clarte }

/// <summary>Les dons appris aux autels et la sève qu'ils consomment. Les dons suivent l'identité.</summary>
public sealed class Magic
{
    public const double MaxSap = 20;
    private readonly string? _path;
    private readonly SortedSet<Gift> _known = [];

    public Magic(string? path = null)
    {
        _path = path;
        try
        {
            if (path is not null && File.Exists(path))
                foreach (var g in JsonSerializer.Deserialize<Gift[]>(File.ReadAllText(path)) ?? [])
                    if (Enum.IsDefined(g)) _known.Add(g);
        }
        catch (Exception e) when (e is IOException or JsonException) { }
        Selected = _known.FirstOrDefault();
    }

    public double Sap { get; private set; } = MaxSap;
    public Gift Selected { get; private set; }
    public bool Any => _known.Count > 0;
    public bool Knows(Gift g) => _known.Contains(g);

    public static string Name(Gift g) => g switch { Gift.Clarte => "Clarté", _ => g.ToString() };
    public static double Cost(Gift g) => g switch { Gift.Pousse => 4, Gift.Apesanteur => 6, _ => 5 };

    public bool Learn(Gift g)
    {
        if (!_known.Add(g)) return false;
        Selected = g;
        if (_path is not null) File.WriteAllText(_path, JsonSerializer.Serialize(_known.ToArray()));
        return true;
    }

    public void Next()
    {
        if (!Any) return;
        var list = _known.ToList();
        Selected = list[(list.IndexOf(Selected) + 1) % list.Count];
    }

    /// <summary>La sève revient avec le repos ; presque pas le ventre vide.</summary>
    public void Update(double dt, double food, double bonus = 0) =>
        Sap = Math.Min(MaxSap, Sap + dt * (food > 6 ? 0.5 : 0.08) * (1 + bonus));

    public void Eat() => Sap = Math.Min(MaxSap, Sap + 5);
    public void Drink() => Sap = Math.Min(MaxSap, Sap + 12);

    public bool Spend(Gift g)
    {
        if (!Knows(g) || Sap < Cost(g)) return false;
        Sap -= Cost(g);
        return true;
    }
}
