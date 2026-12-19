using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using static SpriteForge.Core.Localization;

namespace SpriteForge.Core;

public class ForgeException(string message, string advice, Exception? inner = null) : Exception(message, inner)
{
    public string Advice { get; } = advice;
    public static ForgeException Unsupported(string reason) => new(Tr("Unsupported"),
        Tr("UnsupportedHelp"), new InvalidDataException(reason));
}
public class RestartRequired() : ForgeException(Tr("Restart"), Tr("RestartHelp"));

public sealed class Settings
{
    // Null means the language has not been confirmed yet, including on upgrade.
    public string? Language { get; set; }
    public string Install { get; set; } = Paths.DefaultInstall;
    public string Cache { get; set; } = Paths.DefaultCache;
    public string Profile { get; set; } = "Balanced";
    public int Jobs { get; set; }
    public bool Animations { get; set; } = true;
    public bool KeepBuild { get; set; }
    public bool KeepDownloads { get; set; } = true;
    public bool PortableCMake { get; set; }
    public bool OptimizeCMake { get; set; } = true;
    public bool CleanTemp { get; set; } = true;
    public bool CheckLauncherUpdates { get; set; } = true;
    public bool InstallLauncherUpdates { get; set; }
    public bool AutoScroll { get; set; } = true;
    public DateTimeOffset RemindAfter { get; set; }
    public string? IgnoredPath { get; set; }
    public string? ResumeTag { get; set; }
}
public sealed record Asset(string Name, long Size, [property: JsonPropertyName("browser_download_url")] string Url, string? Digest);
public sealed record Release([property: JsonPropertyName("tag_name")] string Tag, bool Draft, bool Prerelease, string? Body, Asset[] Assets)
{
    [JsonPropertyName("published_at")] public DateTimeOffset? PublishedAt { get; init; }
    [JsonIgnore] public string Number => Tag.TrimStart('v', 'V');
    [JsonIgnore] public bool Stable => !Draft && !Prerelease && Parse(Tag) != null;
    public static Version? Parse(string? input)
    {
        if (input == null || !Regex.IsMatch(input, @"\A[vV]?\d+\.\d+(?:\.\d+){0,2}\z", RegexOptions.CultureInvariant)
            || !Version.TryParse(input.TrimStart('v', 'V'), out var v)) return null;
        return new(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));
    }
    public static Release Select(IEnumerable<Release> choices) => choices.Where(x => x.Stable)
        .OrderByDescending(x => Parse(x.Tag)).FirstOrDefault() ?? throw ForgeException.Unsupported("No stable release found.");
    public Asset Get(string file, string repo)
    {
        var a = Assets.SingleOrDefault(x => x.Name == file);
        if (a == null || a.Size <= 0 || a.Url != $"https://github.com/{repo}/releases/download/{Tag}/{file}")
            throw ForgeException.Unsupported($"Missing or unexpected asset: {file}");
        return a;
    }
}
public sealed record Recipe(Release Release, Asset Source, string SkiaTag, Asset Skia);
public sealed record FileEntry(string Path, string Hash, long Size);
public sealed record Installation(string Folder, string Version, string Tag, bool Managed, DateTimeOffset Date,
    string[] Dependencies, FileEntry[] Files, string? Id = null)
{
    [JsonIgnore] public string Exe => Path.Combine(Folder, "aseprite.exe");
    [JsonIgnore] public long Size => Files.Sum(f => f.Size);
}
public sealed record LogLine(DateTime Time, string Level, string Text)
{
    public override string ToString() => $"{Time:HH:mm:ss}  {Level,-7}  {Text}";
}
public sealed record ProgressInfo(int Stage, double Fraction = 0, string Detail = "", long Bytes = 0, double Speed = 0, double SecondsLeft = 0)
{
    static readonly string[] StageKeys = ["StageSystem", "StageTools", "StageSource", "StageSkia",
        "StageCMake", "StageCompile", "StageVerifyBuild", "StageInstall", "StageVerifyInstall"];
    public static int StageCount => StageKeys.Length;
    public static string StageName(int index) => Localization.Tr(index >= 0 && index < StageCount ? StageKeys[index] : "Finishing");
    static readonly int[] Weights = [0, 3, 10, 19, 25, 30, 93, 95, 98, 100];
    public int Percent => Stage >= StageCount ? 100 : Weights[Stage] + (int)(Math.Clamp(Fraction, 0, 1) * (Weights[Stage + 1] - Weights[Stage]));
}
public static class Format
{
    public static string Size(long bytes) => Size(bytes, CultureInfo.InvariantCulture);
    internal static string Size(long bytes, CultureInfo culture)
    {
        double n = bytes; int unit = 0;
        while (n >= 1024 && unit < 4) { n /= 1024; unit++; }
        string[] units = culture.TwoLetterISOLanguageName == "fr" ? ["o", "Kio", "Mio", "Gio", "Tio"] : ["B", "KiB", "MiB", "GiB", "TiB"];
        return n.ToString("0.#", culture) + " " + units[unit];
    }
}
