using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;

namespace SpriteForge.Core;

public static class Processes
{
    // Arguments are separate even when install paths contain shell metacharacters.
    public static async Task<int> Run(string exe, IEnumerable<string> args, string cwd, CancellationToken ct,
        Action<string> line, IDictionary<string, string>? env = null, bool unicode = false)
    {
        ct.ThrowIfCancellationRequested();
        var psi = new ProcessStartInfo(exe)
        {
            WorkingDirectory = cwd,
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = unicode ? Encoding.Unicode : Encoding.UTF8
        };
        if (env != null) foreach (var kv in env) psi.Environment[kv.Key] = kv.Value;
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi) ?? throw new IOException("Cannot start " + exe);
        using var registration = ct.Register(() => { try { p.Kill(true); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { } });
        async Task Drain(StreamReader stream)
        {
            while (await stream.ReadLineAsync().ConfigureAwait(false) is string s)
                if (!string.IsNullOrWhiteSpace(s)) lock (p) line(s);
        }
        await Task.WhenAll(Drain(p.StandardOutput), Drain(p.StandardError), p.WaitForExitAsync()).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        return p.ExitCode;
    }

    public static async Task<string> Capture(string exe, string[] args, CancellationToken ct, int seconds = 25)
    {
        var sb = new StringBuilder();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        Dictionary<string, string>? env = null;
        if (Path.GetFileName(exe).Equals("aseprite.exe", StringComparison.OrdinalIgnoreCase))
        {
            // Version probes must not load personal scripts or rewrite user preferences.
            var probe = Path.Combine(Paths.Temp, "VersionProbe");
            Paths.CheckLinks(probe); Directory.CreateDirectory(probe);
            env = new() { { "ASEPRITE_USER_FOLDER", probe } };
        }
        int code = await Run(exe, args, Path.GetDirectoryName(exe)!, timeout.Token, s => sb.AppendLine(s), env);
        if (code != 0) throw new ForgeException($"{Path.GetFileName(exe)} failed its startup check.",
            "Verify the installation and required Windows components.", new IOException($"Exit code {code}. {sb}"));
        return sb.ToString().Trim();
    }

    public static void CheckClosed()
    {
        var list = Process.GetProcessesByName("aseprite");
        foreach (var p in list) p.Dispose();
        if (list.Length > 0) throw new ForgeException("Aseprite is running.", "Save your work, close Aseprite and try again.");
    }
    public static async Task Launch(Installation app)
    {
        if (!Directory.Exists(app.Folder) || !File.Exists(app.Exe)) throw new FileNotFoundException("Missing Aseprite executable.", app.Exe);
        using var p = Process.Start(new ProcessStartInfo(app.Exe) { WorkingDirectory = app.Folder, UseShellExecute = false })
            ?? throw new IOException("Windows could not start Aseprite.");
        for (int i = 0; i < 200; i++)
        {
            await Task.Delay(100).ConfigureAwait(false);
            p.Refresh();
            if (p.HasExited) break;
            if (p.MainWindowHandle != IntPtr.Zero && p.Responding) return;
        }
        throw new ForgeException("Aseprite did not open a window.", "Check for a startup dialog or use Verify installation.");
    }
}

public record ToolSet(string? VisualStudio, string? CMake, string? Ninja, bool Sdk)
{
    public bool NeedsVisualStudio => VisualStudio == null || !Sdk;
    public string Script => Path.Combine(VisualStudio!, @"Common7\Tools\VsDevCmd.bat");
}
public static class ToolDetection
{
    public static string ProgramFiles86 => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
    public static async Task<ToolSet> Detect(CancellationToken ct, bool portableCMake = false)
    {
        string? vs = null;
        string vswhere = Path.Combine(ProgramFiles86, @"Microsoft Visual Studio\Installer\vswhere.exe");
        if (File.Exists(vswhere))
        {
            string paths = await Processes.Capture(vswhere, ["-products", "*", "-version", "[17.0,18.0)", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64", "-property", "installationPath", "-utf8"], ct);
            vs = paths.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(v => File.Exists(Path.Combine(v, @"Common7\Tools\VsDevCmd.bat")) &&
                    Directory.Exists(Path.Combine(v, @"VC\Tools\MSVC")) && Directory.EnumerateDirectories(Path.Combine(v, @"VC\Tools\MSVC")).Any(t => File.Exists(Path.Combine(t, @"bin\Hostx64\x64\cl.exe"))));
        }
        string sdk = Path.Combine(ProgramFiles86, @"Windows Kits\10");
        bool found = new[] { @"Include\10.0.26100.0\um\Windows.h", @"Lib\10.0.26100.0\um\x64\kernel32.lib", @"bin\10.0.26100.0\x64\rc.exe" }.All(x => File.Exists(Path.Combine(sdk, x)));
        async Task<string?> Find(string exe, string extra, Version minimum)
        {
            var dirs = new List<string>();
            foreach (var work in Paths.WorkFolders(Paths.Tools))
            {
                var tool = Store.Read<FileEntry>(Path.Combine(work, "tool.json"));
                if (tool == null || Path.GetFileName(tool.Path) != exe || !InstallationService.Matches(work, tool)) continue;
                dirs.Add(Path.GetDirectoryName(Paths.Safe(work, tool.Path))!);
            }
            if (exe != "cmake.exe" || !portableCMake)
            {
                dirs.Add(extra);
                if (vs != null) dirs.Add(Path.Combine(vs, @"Common7\IDE\CommonExtensions\Microsoft\CMake", exe == "cmake.exe" ? @"CMake\bin" : "Ninja"));
                dirs.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Select(p => p.Trim('"')));
            }
            foreach (var dir in dirs.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!Path.IsPathFullyQualified(dir) || dir.StartsWith('\\')) continue;
                string file = Path.Combine(dir, exe);
                if (!File.Exists(file)) continue;
                try
                {
                    var v = Regex.Match(await Processes.Capture(file, ["--version"], ct, 8), @"\d+\.\d+(\.\d+)?");
                    if (Version.TryParse(v.Value, out var actual) && actual >= minimum) return file;
                }
                catch (Exception) when (!ct.IsCancellationRequested) { }
            }
            return null;
        }
        var cmake = await Find("cmake.exe", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"CMake\bin"), new(3, 20));
        return new(vs, cmake, await Find("ninja.exe", cmake == null ? "" : Path.GetDirectoryName(cmake)!, new(1, 10)), found);
    }
}
public static class Parallelism
{
    [StructLayout(LayoutKind.Sequential)] struct Memory { public uint Length, Load; public ulong Total, Available, Page, FreePage, Virtual, FreeVirtual, Extended; }
    [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Memory info);
    public static int Jobs(Settings s)
    {
        var info = new Memory { Length = (uint)Marshal.SizeOf<Memory>() };
        int cpus = Environment.ProcessorCount;
        int cap = GlobalMemoryStatusEx(ref info) ? Math.Max(1, (int)(info.Available / (1024 * 1024 * 1024)) - 2) : 2;
        int n = s.Jobs > 0 ? s.Jobs : s.Profile switch { "Eco" => cpus / 3, "Performance" => cpus, _ => cpus * 2 / 3 };
        return Math.Clamp(n, 1, Math.Min(cpus, cap));
    }
}
