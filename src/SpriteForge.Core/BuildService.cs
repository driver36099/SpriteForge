using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SpriteForge.Core;

public sealed class BuildService(ForgeLog log, Action<ProgressInfo> show, bool optimizeCMake = true)
{
    static async Task<Dictionary<string, string>> Environment64(ToolSet tools, string cwd, CancellationToken ct)
    {
        var vars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (tools.Script.IndexOfAny(['"', '%', '\r', '\n']) >= 0) throw new InvalidDataException("Invalid Visual Studio path.");
        // One fixed command, using only the local vswhere path. Never append user input or release notes.
        int code = await Processes.Run(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            ["/d", "/u", "/v:off", "/c", "call", tools.Script, "-no_logo", "-arch=x64", "-host_arch=x64", "-winsdk=10.0.26100.0", "&&", "set"], cwd, ct,
            line => { int i = line.IndexOf('='); if (i > 0) vars[line[..i]] = line[(i + 1)..]; }, unicode: true);
        if (code != 0 || !vars.ContainsKey("VCToolsInstallDir") || !vars.ContainsKey("WindowsSdkDir") || vars.GetValueOrDefault("VSCMD_ARG_TGT_ARCH") != "x64")
            throw new ForgeException("MSVC could not initialize the x64 environment.", "Repair Visual Studio 2022 C++ tools and Windows SDK 26100 in Visual Studio Installer.");
        vars["PATH"] = Path.GetDirectoryName(tools.Ninja) + ";" + Path.GetDirectoryName(tools.CMake) + ";" + vars["PATH"];
        vars["CC"] = "cl.exe"; vars["CXX"] = "cl.exe"; vars["VSLANG"] = "1033";
        vars["NINJA_STATUS"] = "[%f/%t] ";
        return vars;
    }
    public static (int Done, int Total)? Tasks(string line)
    {
        var match = Regex.Match(line, @"^\[(\d+)/(\d+)\]");
        if (match.Success && int.TryParse(match.Groups[1].Value, out int n) && int.TryParse(match.Groups[2].Value, out int t) && n <= t && t > 0) return (n, t);
        return null;
    }
    internal async Task<Dictionary<string, string>> Configure(string work, ToolSet tools, int jobs, CancellationToken ct)
    {
        string src = Path.Combine(work, "src"), build = Path.Combine(work, "out"), skia = Path.Combine(work, "skia");
        string lib = Path.Combine(skia, @"out\Release-x64");
        if (!File.Exists(Path.Combine(lib, "skia.lib")) || !File.Exists(Path.Combine(src, "laf", "CMakeLists.txt")))
            throw ForgeException.Unsupported("Missing Skia x64 library or laf submodule.");
        Directory.CreateDirectory(build);
        show(new(4));
        var env = await Environment64(tools, build, ct);
        log.Info("Configuring CMake with " + env["VCToolsInstallDir"] + " and Windows SDK " + env.GetValueOrDefault("WindowsSDKVersion"));
        using var activity = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var helpers = CancellationTokenSource.CreateLinkedTokenSource(activity.Token);
        var clock = Stopwatch.StartNew();
        var probes = optimizeCMake ? ParallelProbes.Prepare(work, jobs, log) : null;
        var background = probes?.Run(tools, env, log, helpers.Token) ?? Task.CompletedTask;
        int result;
        try
        {
            activity.CancelAfter(TimeSpan.FromMinutes(10));
            List<string> args = ["-S",src,"-B",build,"-G","Ninja","-DCMAKE_BUILD_TYPE=RelWithDebInfo",
            "-DCMAKE_POLICY_VERSION_MINIMUM=3.5","-DCMAKE_MAKE_PROGRAM="+tools.Ninja,"-DLAF_BACKEND=skia",
            "-DSKIA_DIR="+skia,"-DSKIA_LIBRARY_DIR="+lib,"-DSKIA_LIBRARY="+Path.Combine(lib,"skia.lib")];
            // Only temporary probes use Release. The actual build stays RelWithDebInfo.
            if (optimizeCMake) args.Add("-DCMAKE_TRY_COMPILE_CONFIGURATION=Release");
            if (probes != null) args.Add("-DCMAKE_PROJECT_libarchive_INCLUDE:FILEPATH=" + probes.Hook);
            result = await Processes.Run(tools.CMake!, args, build, activity.Token, line =>
            {
                activity.CancelAfter(TimeSpan.FromMinutes(10));
                log.Info(line);
                if (line.StartsWith("-- ")) show(new(4, 0, line[3..]));
            }, env);
        }
        catch (OperationCanceledException e) when (!ct.IsCancellationRequested)
        {
            throw new ForgeException("CMake produced no output for ten minutes.", "Check the logs and Visual Studio installation, then try portable CMake in Build settings.", e);
        }
        finally
        {
            helpers.Cancel();
            await background;
        }
        if (result != 0) throw new ForgeException("CMake configuration failed.", "Check MSVC, SDK and Skia in the logs. In Build settings, try disabling optimized checks or enabling portable CMake.");
        log.Success($"CMake completed in {clock.Elapsed.TotalSeconds:F1} s.");
        return env;
    }
    public async Task<string> Compile(string work, ToolSet tools, int jobs, CancellationToken ct)
    {
        var env = await Configure(work, tools, jobs, ct);
        string build = Path.Combine(work, "out");
        log.Info($"Building aseprite with {jobs} parallel jobs.");
        show(new(5));
        var sw = Stopwatch.StartNew();
        int result = await Processes.Run(tools.Ninja!, ["-C", build, "-j", jobs.ToString(), "aseprite"], build, ct, line =>
        {
            if (line.StartsWith("FAILED:") || line.Contains(": error ")) log.Error(line);
            else if (line.Contains(": warning ")) log.Warn(line);
            else log.Info(line);
            if (Tasks(line) is (int n, int t))
            {
                double eta = n > 10 && sw.Elapsed.TotalSeconds >= 8 ? sw.Elapsed.TotalSeconds * (t - n) / n : 0;
                show(new(5, (double)n / t, $"{n:N0} / {t:N0} tasks", SecondsLeft: eta));
            }
        }, env);
        if (result != 0) throw new ForgeException("Ninja could not finish compiling Aseprite.", "Review the first error in the logs. For memory errors, select Eco or reduce parallel jobs.");
        log.Success("Ninja completed in " + sw.Elapsed.ToString(@"hh\:mm\:ss"));
        return Path.Combine(build, "bin");
    }
}
