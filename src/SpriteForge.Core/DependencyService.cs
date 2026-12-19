using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace SpriteForge.Core;

public sealed record BuildPlan(Recipe Recipe, ToolSet Tools, Asset[] Portable, int Jobs, long DownloadBytes, long Reserve)
{
    public string Summary(string dest)
    {
        string missing = string.Join(", ", new[]{Tools.VisualStudio==null?"VS 2022 C++ Build Tools":null,!Tools.Sdk?"Windows SDK 26100":null,
            Tools.CMake==null?"CMake":null,Tools.Ninja==null?"Ninja":null}.OfType<string>());
        return $"Aseprite {Recipe.Release.Number}  ·  Skia {Recipe.SkiaTag}  ·  {Jobs} jobs\n\n" +
            (missing == "" ? "MSVC x64, Windows SDK, CMake and Ninja detected." : "Required tools to install\n" + missing) +
            $"\n\nDownloads  ·  {Format.Size(DownloadBytes)}" + (Tools.NeedsVisualStudio ? " + Microsoft setup (several GB)" : "") +
            $"\nEstimated disk space  ·  {Format.Size(Reserve)}\nInstall in  ·  {dest}\n\n" +
            "Build for personal use only. Do not redistribute Aseprite." +
            (Tools.NeedsVisualStudio ? " Microsoft setup will ask for approval. Keep it open until it finishes." : "");
    }
}
public sealed class DependencyService(GitHubReleaseService api, ForgeLog log, Action<ProgressInfo> show)
{
    const long GiB = 1024L * 1024 * 1024;
    readonly DownloadService download = new(log, show);
    public async Task<BuildPlan> Check(Settings s, Installation? current, string? tag, CancellationToken ct)
    {
        show(new(0, 0, "Contacting GitHub"));
        var r = tag == null ? await api.Latest(ct, useRecent: true) : await api.At(tag, ct);
        var dest = Paths.Destination(current?.Folder ?? s.Install);
        if (current != null) InstallationService.RequireOwner(current);
        else if (Directory.Exists(dest) && Directory.EnumerateFileSystemEntries(dest).Any())
            throw new ForgeException("The selected directory is not empty.", "Choose an empty folder or locate an existing installation.");
        if (Paths.Same(dest, s.Cache) || Paths.Below(dest, s.Cache)) throw new ForgeException("The cache overlaps the installation.", "Choose a separate download folder.");
        foreach (var dir in new[] { dest, Paths.Build, Paths.Temp, s.Cache }) Paths.Writable(dir);
        show(new(0, 0, "Checking the release instructions"));
        var recipe = await api.Resolve(r, ct);
        show(new(0, 0, "Detecting Visual Studio, Windows SDK and tools"));
        var tools = await ToolDetection.Detect(ct, s.PortableCMake);
        log.Info(tools.ToString());
        var portable = new List<Asset>();
        if (tools.CMake == null) portable.Add(await api.Portable(true, ct));
        if (tools.Ninja == null) portable.Add(await api.Portable(false, ct));
        long bytes = portable.Concat([recipe.Source, recipe.Skia]).Where(a => !DownloadService.Valid(Path.Combine(s.Cache, DownloadService.Key(a)), a)).Sum(a => a.Size);
        var requirements = new[]{(dir:dest,size:GiB),(dir:Paths.Build,size:12*GiB),(dir:s.Cache,size:bytes),
            (dir:Environment.SystemDirectory,size:tools.NeedsVisualStudio?10*GiB:0)};
        foreach (var drive in requirements.GroupBy(x => Path.GetPathRoot(x.dir)!, StringComparer.OrdinalIgnoreCase))
        {
            long need = drive.Sum(x => x.size);
            if (new DriveInfo(drive.Key).AvailableFreeSpace < need) throw new ForgeException("Not enough disk space on " + drive.Key,
                $"Free at least {Format.Size(need)} on this drive or change the location.");
        }
        log.Info("Verified supported procedure for " + r.Tag + " / " + recipe.SkiaTag);
        return new(recipe, tools, portable.ToArray(), Parallelism.Jobs(s), bytes, requirements.Sum(x => x.size));
    }
    public async Task<string> Build(BuildPlan plan, Settings s, string work, CancellationToken ct)
    {
        var tools = plan.Tools;
        var r = plan.Recipe;
        var downloads = new List<string>();
        async Task<string> Get(Asset a, int step)
        {
            var path = await download.Fetch(a, s.Cache, step, ct);
            downloads.Add(path);
            return path;
        }
        show(new(1));
        if (tools.NeedsVisualStudio) await InstallVisualStudio(ct);
        foreach (var asset in plan.Portable)
        {
            string tool = Paths.Scratch(Paths.Tools);
            try
            {
                Archives.Extract(await Get(asset, 1), Path.Combine(tool, "portable"), ct);
                var binary = Paths.Walk(tool).SingleOrDefault(f => Path.GetFileName(f) == (asset.Name.StartsWith("cmake-") ? "cmake.exe" : "ninja.exe"))
                    ?? throw new InvalidDataException("Tool not found after extraction.");
                Store.Write(Path.Combine(tool, "tool.json"), new FileEntry(Path.GetRelativePath(tool, binary), Paths.Hash(binary), new FileInfo(binary).Length));
            }
            catch { Paths.RemoveWork(tool); throw; }
        }
        if (tools.NeedsVisualStudio || plan.Portable.Length > 0) tools = await ToolDetection.Detect(ct, s.PortableCMake);
        if (tools.NeedsVisualStudio || tools.CMake == null || tools.Ninja == null)
            throw new ForgeException("Build tools are incomplete.", "Open Visual Studio Installer and check MSVC v143 x64 and Windows 11 SDK 26100. Check CMake and Ninja, then retry.");
        show(new(2));
        string src = Path.Combine(work, "src");
        var zip = await Get(r.Source, 2);
        show(new(2, 1, "Extracting source files"));
        Archives.Extract(zip, src, ct);
        string sk = File.ReadAllText(Path.Combine(src, "laf", "misc", "skia-tag.txt")).Trim();
        if (sk != r.SkiaTag || !File.Exists(Path.Combine(src, "EULA.txt"))) throw ForgeException.Unsupported("Archive does not match the reviewed release.");
        GitHubReleaseService.ValidateInstructions(File.ReadAllText(Path.Combine(src, "INSTALL.md")), sk);
        show(new(3));
        var skZip = await Get(r.Skia, 3);
        show(new(3, 1, "Extracting Skia"));
        Archives.Extract(skZip, Path.Combine(work, "skia"), ct);
        var bin = await new BuildService(log, show, s.OptimizeCMake).Compile(work, tools, Math.Min(plan.Jobs, Parallelism.Jobs(s)), ct);
        File.Copy(Path.Combine(src, "EULA.txt"), Path.Combine(bin, "EULA.txt"), true);
        if (!s.KeepDownloads)
            foreach (string path in downloads) try { File.Delete(path); } catch (IOException e) { log.Warn(e.Message); }
        return bin;
    }
    async Task InstallVisualStudio(CancellationToken ct)
    {
        var temp = Paths.Scratch(Paths.Temp);
        try
        {
            string file = Path.Combine(temp, "vs_BuildTools.exe");
            await download.Download(new("Visual Studio Build Tools", 0, "https://aka.ms/vs/17/release/vs_BuildTools.exe", null), file, 1, ct);
            using var guard = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            Authenticode.VerifyMicrosoft(file);
            var psi = new ProcessStartInfo(file) { UseShellExecute = true, Verb = "runas", WorkingDirectory = temp };
            var buildTools = Path.Combine(ToolDetection.ProgramFiles86, @"Microsoft Visual Studio\2022\BuildTools");
            if (File.Exists(Path.Combine(buildTools, @"Common7\Tools\VsDevCmd.bat")))
                foreach (string a in new[] { "modify", "--installPath", buildTools }) psi.ArgumentList.Add(a);
            foreach (string a in new[]{"--wait","--norestart","--add","Microsoft.VisualStudio.Workload.VCTools","--add",
                "Microsoft.VisualStudio.Component.VC.Tools.x86.x64","--add","Microsoft.VisualStudio.Component.Windows11SDK.26100"}) psi.ArgumentList.Add(a);
            ct.ThrowIfCancellationRequested();
            show(new(1, 0, "Complete Microsoft setup. To cancel setup, use its own window."));
            using var setup = Process.Start(psi) ?? throw new IOException("Setup did not open.");
            // Never terminate an elevated installer while it is changing shared components.
            await setup.WaitForExitAsync();
            if (setup.ExitCode is 3010 or 1641) throw new RestartRequired();
            ct.ThrowIfCancellationRequested();
            if (setup.ExitCode != 0) throw new ForgeException("Microsoft setup did not complete.", "Finish installation in Visual Studio Installer, restart if requested, then retry.", new IOException("Exit " + setup.ExitCode));
        }
        finally { Paths.RemoveWork(temp); }
    }
}

public static class Authenticode
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileInfo { public uint cb; public IntPtr path, handle, subject; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Trust { public uint cb; public IntPtr policy, sip; public uint ui, revocation, choice; public IntPtr info; public uint action; public IntPtr state, url; public uint flags, context; public IntPtr signature; }
    [DllImport("wintrust.dll", ExactSpelling = true)] static extern int WinVerifyTrust(IntPtr hwnd, ref Guid action, ref Trust data);
    public static void VerifyMicrosoft(string path)
    {
        var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
        var info = new FileInfo { cb = (uint)Marshal.SizeOf<FileInfo>(), path = Marshal.StringToCoTaskMemUni(path) };
        var ptr = Marshal.AllocHGlobal((int)info.cb);
        try
        {
            Marshal.StructureToPtr(info, ptr, false);
            var trust = new Trust { cb = (uint)Marshal.SizeOf<Trust>(), ui = 2, revocation = 1, choice = 1, info = ptr, flags = 0x80 };
            if (WinVerifyTrust(new IntPtr(-1), ref action, ref trust) != 0)
                throw new ForgeException("The Microsoft installer signature is not trusted.", "Check your connection and Windows certificate updates, then retry.");
            // The new loader handles certificate files but not embedded Authenticode signatures.
#pragma warning disable SYSLIB0057
            using var cert = X509Certificate.CreateFromSignedFile(path);
#pragma warning restore SYSLIB0057
            if (!cert.Subject.Split(", ").Contains("O=Microsoft Corporation"))
                throw new InvalidDataException("Unexpected Microsoft installer signer.");
        }
        finally { Marshal.FreeHGlobal(ptr); Marshal.FreeCoTaskMem(info.path); }
    }
}
