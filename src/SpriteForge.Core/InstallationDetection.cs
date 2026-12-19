using Microsoft.Win32;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SpriteForge.Core;

public static class InstallationDetection
{
    public static string? VersionAt(string path)
    {
        if (!File.Exists(path) || !Path.GetFileName(path).Equals("aseprite.exe", StringComparison.OrdinalIgnoreCase)) return null;
        var info = FileVersionInfo.GetVersionInfo(path);
        if (!string.Equals(info.ProductName, "Aseprite", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(info.FileDescription, "Aseprite", StringComparison.OrdinalIgnoreCase)) return null;
        if (!File.Exists(Path.Combine(Path.GetDirectoryName(path)!, @"data\gui.xml"))) return null;
        return $"{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}" + (info.FilePrivatePart > 0 ? "." + info.FilePrivatePart : "");
    }
    public static Installation Locate(string selected)
    {
        foreach (string exe in Directory.Exists(selected) ? new[] { Path.Combine(selected, "aseprite.exe"), Path.Combine(selected, @"bin\aseprite.exe") } : new[] { selected })
        {
            string? version = VersionAt(exe);
            if (version != null) return new(Path.GetDirectoryName(Path.GetFullPath(exe))!, version, "v" + version, false, File.GetCreationTimeUtc(exe), [], []);
        }
        throw new ForgeException("No valid Aseprite installation was found.", "Choose aseprite.exe or its folder, including the original data directory.");
    }
    public static IEnumerable<string> SteamLibraries(string steam)
    {
        yield return steam;
        string file = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
        if (!File.Exists(file) || new FileInfo(file).Length > 4 * 1024 * 1024) yield break;
        foreach (var line in File.ReadLines(file))
        {
            var match = Regex.Match(line, "^\\s*\"(?:path|\\d+)\"\\s*\"([A-Za-z]:\\\\[^\"]+)\"", RegexOptions.IgnoreCase);
            if (match.Success) yield return match.Groups[1].Value.Replace(@"\\", @"\");
        }
    }
    static IEnumerable<string> Candidates(Settings s)
    {
        yield return s.Install;
        yield return Paths.DefaultInstall;
        foreach (var folder in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData })
        {
            string root = Environment.GetFolderPath(folder);
            yield return Path.Combine(root, "Aseprite");
            yield return Path.Combine(root, @"Programs\Aseprite");
        }
        var steam = new[]{Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string,
            Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath",null) as string,
            Path.Combine(ToolDetection.ProgramFiles86,"Steam")};
        foreach (var root in steam.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string[] libraries;
            try { libraries = SteamLibraries(root).ToArray(); } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }
            foreach (var l in libraries) yield return Path.Combine(l, @"steamapps\common\Aseprite");
        }
    }
    public static Installation? Detect(Settings s, ForgeLog log)
    {
        Installation? saved;
        try { saved = Store.Read<Installation>(Paths.Manifest); }
        catch (System.Text.Json.JsonException e)
        {
            log.Warn("Installation record is damaged. Treating detected copies as external. " + e.Message);
            File.Move(Paths.Manifest, Paths.Manifest + "." + Guid.NewGuid().ToString("N") + ".invalid");
            saved = null;
        }
        if (saved?.Managed == true)
        {
            try { InstallationService.RequireOwner(saved); return saved; }
            catch (Exception e) { log.Warn("Cannot establish installation ownership. " + e.Message); }
        }
        var all = Candidates(s);
        if (saved != null) all = all.Prepend(saved.Folder);
        foreach (var dir in all.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (!Directory.Exists(dir)) continue;
                var found = Locate(dir);
                if (s.IgnoredPath != null && Paths.Same(found.Folder, s.IgnoredPath)) continue;
                return found;
            }
            catch (Exception e) when (e is IOException or ForgeException or UnauthorizedAccessException) { }
        }
        return null;
    }
}
