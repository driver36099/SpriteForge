using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Reflection;
using System.Text.RegularExpressions;

namespace SpriteForge.Core;

public sealed class LauncherUpdateService(GitHubReleaseService api, ForgeLog log, Action<ProgressInfo> show)
{
    // Set both values at release time after establishing the publisher's repository and key.
    public static readonly string Repository = "";
    public static readonly string PublicKeyPem = "";
    public static bool Enabled => Regex.IsMatch(Repository, @"\A[\w.-]+/[\w.-]+\z") && PublicKeyPem.Contains("BEGIN PUBLIC KEY");
    public static string Version => typeof(LauncherUpdateService).Assembly.GetName().Version!.ToString(3);
    public async Task<Release?> Check(CancellationToken ct)
    {
        if (!Enabled) throw new ForgeException("Launcher updates are not configured.", "This build has no official SpriteForge repository or signing key.");
        var latest = await api.Latest(ct, Repository);
        return Release.Parse(latest.Tag) > Release.Parse(Version) ? latest : null;
    }
    public static bool Verify(string file, string tag, byte[] signature, string key)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(key);
        return rsa.KeySize >= 3072 && rsa.VerifyData(Encoding.UTF8.GetBytes(tag + "\n" + Paths.Hash(file)), signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }
    public async Task Start(Release release, CancellationToken ct)
    {
        if (!Enabled || !release.Stable || Release.Parse(release.Tag) <= Release.Parse(Version)) throw new InvalidOperationException();
        var exe = release.Get("SpriteForge.exe", Repository);
        var sig = release.Get("SpriteForge.exe.sig", Repository);
        if (sig.Size > 8192) throw new InvalidDataException("Invalid signature asset.");
        string target = Environment.ProcessPath!;
        if (!Path.GetFileName(target).Equals("SpriteForge.exe", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("The standalone launcher must be named SpriteForge.exe.");
        Paths.CheckLinks(target);
        Paths.Writable(Path.GetDirectoryName(target)!);
        string work = Paths.Scratch(Paths.Temp);
        try
        {
            string update = Path.Combine(work, "SpriteForge.exe");
            var d = new DownloadService(log, show);
            await d.Download(exe, update, 1, ct);
            await d.Download(sig, update + ".sig", 1, ct);
            if (!Verify(update, release.Tag, File.ReadAllBytes(update + ".sig"), PublicKeyPem))
                throw new ForgeException("SpriteForge update signature failed.", "The existing launcher was kept. Contact the publisher.");
            ct.ThrowIfCancellationRequested();
            using var child = Process.Start(new ProcessStartInfo(update)
            {
                UseShellExecute = false,
                WorkingDirectory = work,
                ArgumentList = { "--apply-update", Environment.ProcessId.ToString(), release.Tag }
            });
            if (child == null) throw new IOException("Update helper did not start.");
            using var ready = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SpriteForge-handoff-" + child.Id);
            if (!ready.WaitOne(TimeSpan.FromSeconds(20))) throw new IOException("Update helper did not acknowledge.");
        }
        catch { try { Paths.RemoveWork(work); } catch { } throw; }
    }
    public static bool Apply(string[] args)
    {
        if (!Enabled || args.Length != 3 || !int.TryParse(args[1], out int pid) || Release.Parse(args[2]) != Release.Parse(Version)) return false;
        string self = Environment.ProcessPath!;
        if (!Paths.IsScratch(Path.GetDirectoryName(self)!) || !Verify(self, args[2], File.ReadAllBytes(self + ".sig"), PublicKeyPem)) return false;
        using var parent = Process.GetProcessById(pid);
        string target = parent.MainModule!.FileName;
        if (!Path.GetFileName(target).Equals("SpriteForge.exe", StringComparison.OrdinalIgnoreCase) ||
            FileVersionInfo.GetVersionInfo(target).ProductName != "SpriteForge" || Paths.Same(self, target)) return false;
        Paths.CheckLinks(target);
        using var ready = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SpriteForge-handoff-" + Environment.ProcessId);
        ready.Set();
        if (!parent.WaitForExit(30000)) return false;
        string temp = target + "." + Guid.NewGuid().ToString("N"), previous = temp + ".bak";
        File.Copy(self, temp);
        if (Paths.Hash(temp) != Paths.Hash(self)) throw new InvalidDataException("Update copy mismatch.");
        File.Replace(temp, target, previous);
        string evt = @"Local\SpriteForge-ready-" + Guid.NewGuid().ToString("N");
        using var ack = new EventWaitHandle(false, EventResetMode.ManualReset, evt);
        try
        {
            using var restarted = Process.Start(new ProcessStartInfo(target) { UseShellExecute = false, ArgumentList = { "--update-ready", evt } })!;
            if (!ack.WaitOne(TimeSpan.FromSeconds(35)))
            {
                if (!restarted.HasExited) { restarted.Kill(); restarted.WaitForExit(); }
                throw new IOException("The new launcher failed its startup check.");
            }
        }
        catch
        {
            File.Replace(previous, target, null);
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = false });
            return false;
        }
        File.Delete(previous);
        return true;
    }
}
