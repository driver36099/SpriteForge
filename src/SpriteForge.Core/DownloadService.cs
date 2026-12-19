using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SpriteForge.Core;

public sealed class DownloadService(ForgeLog log, Action<ProgressInfo> show)
{
    public static string Key(Asset a)
    {
        if (!Regex.IsMatch(a.Digest ?? "", @"\Asha256:[0-9a-fA-F]{64}\z")) throw ForgeException.Unsupported("A SHA-256 digest is required for " + a.Name);
        return "sf-" + a.Digest![7..].ToLowerInvariant() + ".zip";
    }
    public static IEnumerable<string> CacheFiles(string dir)
    {
        Paths.CheckLinks(dir);
        if (!Directory.Exists(dir)) yield break;
        foreach (var f in Directory.EnumerateFiles(dir, "sf-*.zip"))
        {
            if (!Regex.IsMatch(Path.GetFileName(f), "^sf-[0-9a-f]{64}\\.zip$")) continue;
            Paths.CheckLinks(f);
            if (Paths.Hash(f).Equals(Path.GetFileName(f)[3..67], StringComparison.OrdinalIgnoreCase)) yield return f;
        }
    }
    public static bool Valid(string path, Asset a) => File.Exists(path) && new FileInfo(path).Length == a.Size
        && ("sha256:" + Paths.Hash(path)).Equals(a.Digest, StringComparison.OrdinalIgnoreCase);
    public async Task<string> Fetch(Asset a, string cache, int stage, CancellationToken ct)
    {
        string path = Path.Combine(cache, Key(a));
        Paths.CheckLinks(path);
        if (Valid(path, a))
        {
            log.Info("Using verified cache: " + a.Name);
            return path;
        }
        Directory.CreateDirectory(cache);
        if (File.Exists(path)) File.Move(path, path + "." + Guid.NewGuid().ToString("N") + ".invalid");
        await Download(a, path, stage, ct);
        return path;
    }
    public async Task Download(Asset a, string path, int stage, CancellationToken ct)
    {
        for (int attempt = 1; ; attempt++)
        {
            string part = path + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                log.Info("Downloading " + a.Name);
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
                limit.CancelAfter(TimeSpan.FromSeconds(45));
                using var r = await GitHubReleaseService.Open(a.Url, limit.Token);
                long total = r.Content.Headers.ContentLength ?? a.Size;
                if (total > 1024L * 1024 * 1024 || (a.Size > 0 && total != a.Size)) throw new InvalidDataException("Unexpected download size.");
                await using var input = await r.Content.ReadAsStreamAsync(limit.Token);
                long size = 0; double last = 0;
                var timer = Stopwatch.StartNew();
                byte[] buffer = new byte[131072];
                await using (var output = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, true))
                {
                    int read;
                    while ((read = await input.ReadAsync(buffer, limit.Token)) != 0)
                    {
                        limit.CancelAfter(TimeSpan.FromSeconds(45));
                        size += read;
                        if (size > (total > 0 ? total : 1024L * 1024 * 1024)) throw new InvalidDataException("Download too large.");
                        await output.WriteAsync(buffer.AsMemory(0, read), limit.Token);
                        double t = timer.Elapsed.TotalSeconds;
                        if (t - last > 0.15 || size == total)
                        {
                            double rate = size / Math.Max(.001, t);
                            show(new(stage, total > 0 ? (double)size / total : 0, a.Name, size, rate, t > 2 && total > 0 ? (total - size) / rate : 0));
                            last = t;
                        }
                    }
                }
                if (size == 0 || (total > 0 && size != total)) throw new IOException("Incomplete download.");
                if (a.Digest != null && !("sha256:" + Paths.Hash(part)).Equals(a.Digest, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("SHA-256 mismatch: " + a.Name);
                ct.ThrowIfCancellationRequested();
                File.Move(part, path);
                log.Success($"Downloaded {a.Name} ({Format.Size(size)})");
                return;
            }
            catch (Exception e) when (!ct.IsCancellationRequested && attempt < 3 && e is HttpRequestException or TaskCanceledException or IOException)
            {
                log.Warn("Download interrupted. Retrying. " + e.Message);
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
            }
            finally { if (File.Exists(part)) File.Delete(part); }
        }
    }
}
