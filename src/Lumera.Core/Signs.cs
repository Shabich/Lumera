namespace Lumera.Core;

/// <summary>Le texte des panneaux : court, sans caractères de contrôle.</summary>
public static class Signs
{
    public const int MaxLength = 64;

    public static string Clean(string? text)
    {
        var clean = new System.Text.StringBuilder();
        foreach (var c in text ?? "")
            if (!char.IsControl(c) && clean.Length < MaxLength) clean.Append(c);
        var result = clean.ToString().Trim();
        // On ne coupe pas un émoji en deux.
        return result.Length > 0 && char.IsHighSurrogate(result[^1]) ? result[..^1] : result;
    }
}
