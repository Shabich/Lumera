#nullable enable
using System.Text.Json;

namespace Lumera.Eos;

/// <summary>Les cinq valeurs du portail Epic. Jamais écrites dans le code, ni affichées, ni journalisées.</summary>
public sealed class EosKeys
{
    public string ProductId { get; init; } = "";
    public string SandboxId { get; init; } = "";
    public string DeploymentId { get; init; } = "";
    public string ClientId { get; init; } = "";
    public string ClientSecret { get; init; } = "";

    public override string ToString() => "clés Epic (masquées)";

    private bool Complete => ProductId.Length > 0 && SandboxId.Length > 0 && DeploymentId.Length > 0 &&
                             ClientId.Length > 0 && ClientSecret.Length > 0;

    /// <summary>Le premier fichier complet parmi ceux proposés, sinon les clés mises dans le programme.</summary>
    public static EosKeys? Load(IEnumerable<string> files)
    {
        foreach (var file in files)
            if (File.Exists(file) && Parse(File.ReadAllText(file)) is { } keys)
                return keys;
        using var inside = typeof(EosKeys).Assembly.GetManifestResourceStream("epic.json");
        return inside is null ? null : Parse(new StreamReader(inside).ReadToEnd());
    }

    public static EosKeys? Parse(string json)
    {
        try
        {
            var keys = JsonSerializer.Deserialize<EosKeys>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return keys is { Complete: true } ? keys : null;
        }
        // Pas le message de l'erreur : il pourrait recopier une partie du fichier.
        catch (JsonException) { return null; }
    }
}
