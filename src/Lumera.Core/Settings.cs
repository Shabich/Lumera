using System.Text.Json;

namespace Lumera.Core;

public enum Quality { Bas, Moyen, Eleve }

/// <summary>Les réglages de cet ordinateur.</summary>
public sealed record Settings(Quality Quality = Quality.Moyen, int Radius = 8, int TextureSize = 32, bool Minimap = true, int Effects = 80, int Music = 60, int Look = 0)
{
    public const int MinRadius = 3, MaxRadius = 14;

    /// <summary>Les trois réglages tout faits ; chacun reste modifiable ensuite.</summary>
    public Settings With(Quality quality) => quality switch
    {
        Quality.Bas => this with { Quality = quality, Radius = 5, TextureSize = 16 },
        Quality.Moyen => this with { Quality = quality, Radius = 8, TextureSize = 32 },
        _ => this with { Quality = quality, Radius = 12, TextureSize = 32 },
    };

    public static Settings Load(string path)
    {
        try
        {
            if (File.Exists(path) && JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) is { } s)
                return s with
                {
                    Quality = Enum.IsDefined(s.Quality) ? s.Quality : Quality.Moyen,
                    Radius = Math.Clamp(s.Radius, MinRadius, MaxRadius),
                    TextureSize = s.TextureSize is 1 or 16 ? s.TextureSize : 32,
                    Effects = Math.Clamp(s.Effects, 0, 100),
                    Music = Math.Clamp(s.Music, 0, 100),
                    Look = Math.Clamp(s.Look, 0, Creatures.Variants(Species.Veilleur) - 1),
                };
        }
        catch (Exception e) when (e is IOException or JsonException) { }
        return new Settings();
    }

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this));
}
