using System.Globalization;
using System.Resources;

namespace SpriteForge.Core;

// Only presentation follows this selection. Build arguments, tags, paths and
// serialized values keep their original, culture-independent representation.
public sealed class Localization
{
    internal static readonly ResourceManager Resources = new("SpriteForge.Core.Strings", typeof(Localization).Assembly);
    public static Localization Current { get; private set; } = new("en");
    public CultureInfo Culture { get; }
    public string Language => Culture.TwoLetterISOLanguageName;

    Localization(string language) => Culture = CultureInfo.GetCultureInfo(language == "fr" ? "fr-FR" : "en-US");
    public static bool Supported(string? language) => language is "en" or "fr";
    public static void Select(string? language) => Current = new(language == "fr" ? "fr" : "en");

    public string this[string key] => Resources.GetString(key, Culture) ?? throw new MissingManifestResourceException(key);

    public static string Tr(string key) => Current[key];
    public static string Tr(string key, params object[] values) => string.Format(Current.Culture, Current[key], values);
    public static string UiSize(long bytes) => Format.Size(bytes, Current.Culture);
}
