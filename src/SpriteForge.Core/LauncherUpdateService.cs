using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using static SpriteForge.Core.Localization;

namespace SpriteForge.Core;

public sealed class LauncherUpdateService(GitHubReleaseService api, ForgeLog log, Action<ProgressInfo> show)
{
    public const string Repository = "driver36099/SpriteForge";
    public static readonly string PublicKeyPem = ReadKey();
    public static bool Enabled => PublicKeyPem.Length > 0;
    static string ReadKey()
    {
        using var stream = typeof(LauncherUpdateService).Assembly.GetManifestResourceStream("SpriteForge.Publisher");
        if (stream == null) return "";
        using var reader = new StreamReader(stream);
        string pem = reader.ReadToEnd();
        if (!pem.StartsWith("-----BEGIN PUBLIC KEY-----", StringComparison.Ordinal)) return "";
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            return rsa.KeySize >= 3072 ? pem : "";
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException) { return ""; }
    }

    public static bool IsNewer(Release candidate) => candidate.Stable &&
        Regex.IsMatch(candidate.Tag, @"\Av(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)\z", RegexOptions.CultureInvariant) &&
        Release.Parse(candidate.Tag) > Release.Parse(Version);

    public static bool HasPackage(Release release)
    {
        bool AssetOk(string file, long maxBytes)
        {
            var matches = release.Assets.Where(a => a.Name == file).ToArray();
            return matches is [var asset] && asset.Size > 0 && asset.Size <= maxBytes &&
                asset.Url == $"https://github.com/{Repository}/releases/download/{release.Tag}/{file}" &&
                (asset.Digest == null || Regex.IsMatch(asset.Digest, @"\Asha256:[0-9a-fA-F]{64}\z"));
        }
        return release.Assets is not null && AssetOk("SpriteForge.exe", 512L * 1024 * 1024) &&
            AssetOk("SpriteForge.exe.sig", 8192);
    }

    public static string Version => typeof(LauncherUpdateService).Assembly.GetName().Version!.ToString(3);
    public async Task<Release?> Check(CancellationToken ct)
    {
        // Metadata and release notes are useful even in a build without a pinned key.
        // Both Start and Apply independently require the key before installing anything.
        var latest = await api.Latest(ct, Repository);
        return IsNewer(latest) ? latest : null;
    }
    public static bool Verify(string file, string tag, byte[] signature, string key)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(key);
        return rsa.KeySize >= 3072 && rsa.VerifyData(Encoding.UTF8.GetBytes(tag + "\n" + Paths.Hash(file)), signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }
    public async Task Start(Release release, CancellationToken ct)
    {
        if (!Enabled || !IsNewer(release) || !HasPackage(release))
            throw new ForgeException(Tr("LauncherIncomplete"), Tr("LauncherIncompleteHelp"));
        var exe = release.Get("SpriteForge.exe", Repository);
        var sig = release.Get("SpriteForge.exe.sig", Repository);
        string target = Environment.ProcessPath!;
        if (!Path.GetFileName(target).Equals("SpriteForge.exe", StringComparison.OrdinalIgnoreCase)
            || FileVersionInfo.GetVersionInfo(target).ProductName != "SpriteForge"
            || File.Exists(Path.ChangeExtension(target, ".runtimeconfig.json")))
            throw new ForgeException(Tr("StandaloneRequired"), Tr("StandaloneHelp"));
        Paths.CheckLinks(target);
        Paths.Writable(Path.GetDirectoryName(target)!);
        string work = Paths.Scratch(Paths.Temp);
        try
        {
            string update = Path.Combine(work, "SpriteForge.exe");
            var d = new DownloadService(log, show);
            await d.Download(sig, update + ".sig", 1, ct);
            await d.Download(exe, update, 1, ct);
            if (!Verify(update, release.Tag, File.ReadAllBytes(update + ".sig"), PublicKeyPem))
                throw new ForgeException(Tr("SignatureError"), Tr("SignatureErrorHelp"));
            var info = FileVersionInfo.GetVersionInfo(update);
            if (info.ProductName != "SpriteForge" || $"v{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}" != release.Tag)
                throw new ForgeException(Tr("LauncherIncomplete"), Tr("LauncherIncompleteHelp"));
            ct.ThrowIfCancellationRequested();
            show(new ProgressInfo(0, 1, "restart"));
            using var child = Process.Start(new ProcessStartInfo(update)
            {
                UseShellExecute = false,
                WorkingDirectory = work,
                ArgumentList = { "--apply-update", Environment.ProcessId.ToString(), release.Tag }
            });
            if (child == null) throw new IOException("Update helper did not start.");
            using var ready = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SpriteForge-handoff-" + child.Id);
            if (!WaitForStartup(child, ready)) throw new IOException("Update helper did not acknowledge.");
        }
        catch { try { Paths.RemoveWork(work); } catch { } throw; }
    }
    public static bool Apply(string[] args)
    {
        if (!Enabled || args.Length != 3 || !int.TryParse(args[1], out int pid) || Release.Parse(args[2]) != Release.Parse(Version)) return false;
        string self = Environment.ProcessPath!;
        Paths.CheckLinks(self);
        string source = Path.GetDirectoryName(self)!;
        if (!Paths.Same(Path.GetDirectoryName(source)!, Paths.Temp) || !Paths.IsScratch(source) ||
            !Path.GetFileName(self).Equals("SpriteForge.exe", StringComparison.OrdinalIgnoreCase)) return false;
        Paths.CheckLinks(self + ".sig");
        if (new FileInfo(self + ".sig").Length > 8192 || !Verify(self, args[2], File.ReadAllBytes(self + ".sig"), PublicKeyPem)) return false;
        using var parent = Process.GetProcessById(pid);
        string target = parent.MainModule!.FileName;
        var installed = FileVersionInfo.GetVersionInfo(target);
        if (!Path.GetFileName(target).Equals("SpriteForge.exe", StringComparison.OrdinalIgnoreCase) ||
            installed.ProductName != "SpriteForge" || Paths.Same(self, target) ||
            new Version(installed.FileMajorPart, installed.FileMinorPart, installed.FileBuildPart) >= System.Version.Parse(Version)) return false;
        Paths.CheckLinks(target);
        using var ready = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SpriteForge-handoff-" + Environment.ProcessId);
        ready.Set();
        if (!parent.WaitForExit(30000)) return false;
        bool updated = ReplaceVerified(self, target, args[2], File.ReadAllBytes(self + ".sig"), PublicKeyPem,
            () => StartAndConfirm(target));
        if (!updated) Process.Start(new ProcessStartInfo(target) { UseShellExecute = false })?.Dispose();
        return updated;
    }

    // Only the handoff above accepts a path from another process. Keep the
    // transaction independently testable with files in a disposable directory.
    internal static bool ReplaceVerified(string source, string target, string tag, byte[] signature, string publicKey, Action restart)
    {
        string temp = target + "." + Guid.NewGuid().ToString("N"), previous = temp + ".bak";
        File.Copy(source, temp);
        try
        {
            if (!Verify(temp, tag, signature, publicKey)) throw new InvalidDataException("Update copy mismatch.");
            File.Replace(temp, target, previous);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }

        try { restart(); }
        catch
        {
            File.Replace(previous, target, null);
            return false;
        }
        File.Delete(previous);
        return true;
    }

    static bool WaitForStartup(Process process, EventWaitHandle ready)
    {
        // First-time extraction of the self-contained runtime can take tens of
        // seconds. An early process exit should still fail promptly.
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromSeconds(90))
        {
            if (ready.WaitOne(250)) return true;
            if (process.HasExited) return false;
        }
        return false;
    }

    static void StartAndConfirm(string target)
    {
        string evt = @"Local\SpriteForge-ready-" + Guid.NewGuid().ToString("N");
        using var ack = new EventWaitHandle(false, EventResetMode.ManualReset, evt);
        using var restarted = Process.Start(new ProcessStartInfo(target)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(target)!,
            ArgumentList = { "--update-ready", evt }
        }) ?? throw new IOException("The new launcher did not start.");
        if (!WaitForStartup(restarted, ack))
        {
            if (!restarted.HasExited) { restarted.Kill(); restarted.WaitForExit(); }
            throw new IOException("The new launcher failed its startup check.");
        }
    }
}
