using System.Text.Json;

namespace Lumera.Core;

public enum Quality { Bas, Moyen, Eleve }

/// <summary>Les ombres du soleil et de la lune : aucune, autour de soi, ou jusqu'au loin.</summary>
public enum ShadowRange { Non, Proches, Loin }

/// <summary>Les réglages de cet ordinateur.</summary>
public sealed record Settings(Quality Quality = Quality.Moyen, int Radius = 8, int TextureSize = 32, bool Minimap = true, int Effects = 80, int Music = 60, int Look = 0,
    int Mouse = 100, int Fov = 75, bool Fullscreen = false, string Name = Settings.DefaultName, bool Guide = true, Dictionary<string, long>? Keys = null,
    int Sharpness = 0, ShadowRange Shadows = ShadowRange.Proches)
{
    /// <summary>En netteté automatique, on ne dessine pas plus de points que ceux d'un écran 2560×1440.</summary>
    private const double AutoPixels = 2560 * 1440;

    public const int MinSharpness = 40, MaxSharpness = 100;

    /// <summary>La part de la largeur réellement dessinée dans le monde (1 = tous les points) ; 0 dans le réglage = automatique.</summary>
    public float RenderScale(int width, int height) => Sharpness > 0
        ? Sharpness / 100f
        : (float)Math.Clamp(Math.Sqrt(AutoPixels / Math.Max(1.0, (double)width * height)), 0.3, 1);
    public const string DefaultName = "Veilleur";
    public const int MaxName = 24;

    public const int MinRadius = 3, MaxRadius = 14, MinFov = 60, MaxFov = 100, MinMouse = 25, MaxMouse = 250;

    /// <summary>Les trois réglages tout faits ; chacun reste modifiable ensuite.</summary>
    public Settings With(Quality quality) => quality switch
    {
        Quality.Bas => this with { Quality = quality, Radius = 5, TextureSize = 16, Shadows = ShadowRange.Non },
        Quality.Moyen => this with { Quality = quality, Radius = 8, TextureSize = 32, Shadows = ShadowRange.Proches },
        _ => this with { Quality = quality, Radius = 12, TextureSize = 32, Shadows = ShadowRange.Loin },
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
                    Shadows = Enum.IsDefined(s.Shadows) ? s.Shadows : ShadowRange.Proches,
                    TextureSize = s.TextureSize is 1 or 16 ? s.TextureSize : 32,
                    Effects = Math.Clamp(s.Effects, 0, 100),
                    Music = Math.Clamp(s.Music, 0, 100),
                    Look = Skin.From(s.Look)?.Code ?? Math.Clamp(s.Look, 0, Creatures.Variants(Species.Veilleur) - 1),
                    Sharpness = s.Sharpness <= 0 ? 0 : Math.Clamp(s.Sharpness, MinSharpness, MaxSharpness),
                    Mouse = Math.Clamp(s.Mouse, MinMouse, MaxMouse),
                    Fov = Math.Clamp(s.Fov, MinFov, MaxFov),
                    Name = string.IsNullOrWhiteSpace(s.Name) ? DefaultName : s.Name.Trim()[..Math.Min(s.Name.Trim().Length, MaxName)],
                };
        }
        catch (Exception e) when (e is IOException or JsonException) { }
        return new Settings();
    }

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this));
}
