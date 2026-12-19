using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

using static SpriteForge.Core.Localization;

namespace SpriteForge.Core;

public static class Paths
{
    // Tests redirect only the application root, never the real user's installation.
    public static string Root { get; internal set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpriteForge");
    public static string DefaultInstall => Path.Combine(Root, "Aseprite");
    public static string DefaultCache => Path.Combine(Root, "Cache");
    public static string Build => Path.Combine(Root, "Build");
    public static string Temp => Path.Combine(Root, "Temp");
    public static string Tools => Path.Combine(Root, "Tools");
    public static string Backups => Path.Combine(Root, "Backups");
    public static string Logs => Path.Combine(Root, "Logs");
    public static string Manifest => Path.Combine(Root, "installation.json");
    public static string Config => Path.Combine(Root, "settings.json");
    public static string Journal => Path.Combine(Root, "transaction.json");
    public static string Previous => Path.Combine(Backups, "previous.json");

    public static bool Same(string a, string b) => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);
    public static bool Below(string root, string file) => !Same(root, file) && Path.GetFullPath(file).StartsWith(Path.GetFullPath(root).TrimEnd('\\', '/') + @"\", StringComparison.OrdinalIgnoreCase);
    public static void CheckLinks(string path)
    {
        for (string? p = Path.GetFullPath(path); p != null; p = Path.GetDirectoryName(p))
        {
            try { if (File.GetAttributes(p).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException("Linked paths are not supported: " + p); }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
    }
    public static string Safe(string root, string relative)
    {
        string[] parts = relative.Replace('/', '\\').Split('\\');
        if (parts.Any(p => p.Length == 0 || p is "." or ".." || p.EndsWith(' ') || p.EndsWith('.') ||
            p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            System.Text.RegularExpressions.Regex.IsMatch(p, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)))
            throw new InvalidDataException("Unsafe path: " + relative);
        string dest = Path.GetFullPath(Path.Combine(root, relative));
        if (!Below(root, dest)) throw new InvalidDataException("Path outside destination.");
        return dest;
    }
    public static string Destination(string dir)
    {
        if (!Path.IsPathFullyQualified(dir) || dir.StartsWith('\\') || dir.Length < 4 || dir[1] != ':' || dir[2] != '\\')
            throw new ForgeException(Tr("LocalFolder"), Tr("LocalFolderHelp"));
        string dest = Safe(dir[..3], Path.TrimEndingDirectorySeparator(dir)[3..]);
        if (Same(dest, Root) || Below(dest, Root) || new[] { Build, Tools, Backups, Temp, Logs, DefaultCache }.Any(p => Same(p, dest) || Below(p, dest)))
            throw new ForgeException(Tr("Reserved"), Tr("ReservedHelp"));
        CheckLinks(dest);
        return dest;
    }
    public static void Writable(string dir)
    {
        CheckLinks(dir);
        Directory.CreateDirectory(dir);
        using var probe = new FileStream(Path.Combine(dir, ".sf-" + Guid.NewGuid().ToString("N")), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
    }
    public static IEnumerable<string> Walk(string dir)
    {
        if (!Directory.Exists(dir)) yield break;
        if (File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException("Cannot follow link: " + dir);
        foreach (var f in Directory.EnumerateFileSystemEntries(dir))
        {
            var a = File.GetAttributes(f);
            if (a.HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException("Cannot follow link: " + f);
            if (!a.HasFlag(FileAttributes.Directory)) yield return f;
            else foreach (var child in Walk(f)) yield return child;
        }
    }
    public static long Size(string dir) => Walk(dir).Sum(f => new FileInfo(f).Length);
    public static string Hash(string path)
    {
        using var s = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(s));
    }
    public static void EmptyParents(string file, string stop)
    {
        for (string? dir = Path.GetDirectoryName(file); dir != null && Below(stop, dir); dir = Path.GetDirectoryName(dir))
        {
            if (!Directory.Exists(dir) || Directory.EnumerateFileSystemEntries(dir).Any()) break;
            Directory.Delete(dir);
        }
    }
    // Only private GUID-named work directories, never a user-selected install/cache root.
    public static string Scratch(string parent)
    {
        CheckLinks(parent);
        var dir = Path.Combine(parent, "sf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, ".work-id"), Path.GetFileName(dir));
        return dir;
    }
    public static IEnumerable<string> WorkFolders(string parent) => Directory.Exists(parent) ?
        Directory.EnumerateDirectories(parent, "sf-*").Where(IsScratch) : [];
    public static bool IsScratch(string dir) => new[] { Build, Temp, Backups, Tools }.Any(p => Same(Path.GetDirectoryName(dir)!, p))
        && System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(dir), "^sf-[0-9a-f]{32}$")
        && File.Exists(Path.Combine(dir, ".work-id")) && File.ReadAllText(Path.Combine(dir, ".work-id")) == Path.GetFileName(dir);
    public static void RemoveWork(string dir)
    {
        if (!Directory.Exists(dir)) return;
        CheckLinks(dir);
        if (!IsScratch(dir)) throw new InvalidOperationException("Unrecognized work folder.");
        string marker = Path.Combine(dir, ".work-id");
        var files = Walk(dir).ToArray();
        foreach (string f in files) if (!Same(f, marker)) File.Delete(f);
        void ClearEmpty(string parent)
        {
            foreach (var d in Directory.EnumerateDirectories(parent))
            {
                if (File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException("Linked directory.");
                ClearEmpty(d); Directory.Delete(d);
            }
        }
        ClearEmpty(dir);
        File.Delete(marker);
        Directory.Delete(dir);
    }
}

public static class Store
{
    public static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    public static T? Read<T>(string file) => File.Exists(file) ? JsonSerializer.Deserialize<T>(File.ReadAllText(file), Json) : default;
    public static void Write<T>(string file, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, value, Json);
            stream.Flush(true);
        }
        File.Move(temp, file, true);
    }
    public static Settings LoadSettings(ForgeLog log)
    {
        try
        {
            var s = Read<Settings>(Paths.Config) ?? new();
            s.Install = Paths.Destination(s.Install);
            if (!Path.IsPathFullyQualified(s.Cache) || s.Cache.StartsWith('\\')) throw new InvalidDataException();
            if (!Localization.Supported(s.Language)) s.Language = null;
            if (s.Profile is not ("Balanced" or "Eco" or "Performance")) s.Profile = "Balanced";
            s.Jobs = Math.Clamp(s.Jobs, 0, Environment.ProcessorCount);
            return s;
        }
        catch (Exception ex)
        {
            log.Warn("Settings could not be read. Defaults restored. " + ex.Message);
            if (File.Exists(Paths.Config)) File.Move(Paths.Config, Paths.Config + "." + Guid.NewGuid().ToString("N") + ".invalid");
            return new();
        }
    }
}

public static class Archives
{
    public static void Extract(string archive, string dir, CancellationToken ct)
    {
        Paths.CheckLinks(dir);
        if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any()) throw new IOException("Extraction requires an empty directory.");
        Directory.CreateDirectory(dir);
        using var zip = ZipFile.OpenRead(archive);
        long total = 0;
        if (zip.Entries.Count is 0 or > 100000) throw new InvalidDataException("Invalid entry count.");
        byte[] buffer = new byte[131072];
        foreach (var e in zip.Entries)
        {
            ct.ThrowIfCancellationRequested();
            if (((e.ExternalAttributes >> 16) & 0xf000) == 0xa000 || (e.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0
                || e.Length > 2L << 30 || (total += e.Length) > 6L << 30) throw new InvalidDataException("Unsupported archive entry.");
            bool folder = e.FullName.EndsWith('/') || e.FullName.EndsWith('\\');
            string f = Paths.Safe(dir, folder ? e.FullName[..^1] : e.FullName);
            if (folder) { Directory.CreateDirectory(f); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(f)!);
            using var input = e.Open();
            using var output = new FileStream(f, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            int read;
            while ((read = input.Read(buffer)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                if (output.Position + read > e.Length) throw new InvalidDataException("Unexpected file size.");
                output.Write(buffer, 0, read);
            }
            if (output.Length != e.Length) throw new InvalidDataException("Truncated file.");
        }
    }
}
