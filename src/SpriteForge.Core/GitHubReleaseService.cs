using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SpriteForge.Core;

public sealed class GitHubReleaseService
{
    const string Repo = "aseprite/aseprite";
    const string Api = "https://api.github.com/repos/";
    const string Raw = "https://raw.githubusercontent.com/";
    static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        ConnectTimeout = TimeSpan.FromSeconds(12),
        UseCookies = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    })
    { Timeout = Timeout.InfiniteTimeSpan };
    record Cached(string? Etag, string Body);
    readonly SemaphoreSlim releaseGate = new(1, 1);
    Release? sessionRelease;
    DateTimeOffset lastChecked;
    static long blockedUntil;
    static string LatestPath => Path.Combine(Paths.Root, "latest.json");
    static T Decode<T>(string text) => JsonSerializer.Deserialize<T>(text, Store.Json) ?? throw new InvalidDataException("Empty metadata.");
    public static bool Trusted(Uri uri) => uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
        uri.Host is "github.com" or "api.github.com" or "raw.githubusercontent.com" or "release-assets.githubusercontent.com"
            or "objects.githubusercontent.com" or "github-releases.githubusercontent.com" or "aka.ms"
            or "download.visualstudio.microsoft.com" or "download.microsoft.com" or "aka.ms.edgesuite.net";
    internal static async Task<HttpResponseMessage> Open(string url, CancellationToken ct, string? etag = null)
    {
        Uri uri = new(url);
        for (int i = 0; i < 7; i++)
        {
            if (!Trusted(uri)) throw new InvalidDataException("Unexpected download host.");
            long until = Interlocked.Read(ref blockedUntil);
            if (uri.Host == "api.github.com" && until > DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                throw Limited(until);
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd("SpriteForge/" + LauncherUpdateService.Version);
            if (EntityTagHeaderValue.TryParse(etag, out var e)) request.Headers.IfNoneMatch.Add(e);
            var r = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            if (r.StatusCode == HttpStatusCode.NotModified || r.IsSuccessStatusCode) return r;
            using (r)
            {
                if ((int)r.StatusCode is >= 300 and < 400 && r.Headers.Location != null)
                { uri = new Uri(uri, r.Headers.Location); continue; }
                if (uri.Host == "api.github.com" && r.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                {
                    long reset = r.Headers.TryGetValues("X-RateLimit-Reset", out var values) && long.TryParse(values.FirstOrDefault(), out var seconds)
                        ? seconds : DateTimeOffset.UtcNow.Add(r.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(1)).ToUnixTimeSeconds();
                    Interlocked.Exchange(ref blockedUntil, reset);
                    throw Limited(reset);
                }
                r.EnsureSuccessStatusCode();
            }
        }
        throw new HttpRequestException("Too many redirects.");
    }
    static ForgeException Limited(long reset) => new("GitHub is limiting requests.",
        $"Try again after {DateTimeOffset.FromUnixTimeSeconds(reset).LocalDateTime:HH:mm:ss}. You can still launch an installed copy.");
    static async Task<string> Metadata(string url, CancellationToken ct, string? cache = null)
    {
        Cached? previous = null;
        if (cache != null) try { previous = Store.Read<Cached>(cache); } catch (JsonException) { }
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(28));
        using var r = await Open(url, limit.Token, previous?.Etag);
        if (r.StatusCode == HttpStatusCode.NotModified && previous != null) return previous.Body;
        await r.Content.LoadIntoBufferAsync(12 * 1024 * 1024, limit.Token);
        string body = await r.Content.ReadAsStringAsync(limit.Token);
        if (cache != null && Decode<Release>(body).Stable) Store.Write(cache, new Cached(r.Headers.ETag?.ToString(), body));
        return body;
    }
    public Release? CachedRelease()
    {
        try { return Store.Read<Cached>(LatestPath) is { } data && Decode<Release>(data.Body) is { Stable: true } r ? r : null; }
        catch (Exception) { return null; }
    }
    public async Task<Release> Latest(CancellationToken ct, string repo = Repo, bool useRecent = false)
    {
        await releaseGate.WaitAsync(ct);
        try
        {
            if (useRecent && repo == Repo && sessionRelease != null && DateTimeOffset.UtcNow - lastChecked < TimeSpan.FromMinutes(2)) return sessionRelease;
            var r = Decode<Release>(await Metadata(Api + repo + "/releases/latest", ct, repo == Repo ? LatestPath : null));
            if (!r.Stable) r = Release.Select(Decode<Release[]>(await Metadata(Api + repo + "/releases?per_page=40", ct)));
            if (repo == Repo) { sessionRelease = r; lastChecked = DateTimeOffset.UtcNow; }
            return r;
        }
        finally { releaseGate.Release(); }
    }
    public async Task<Release> At(string tag, CancellationToken ct)
    {
        if (Release.Parse(tag) == null) throw ForgeException.Unsupported(tag);
        var r = Decode<Release>(await Metadata(Api + Repo + "/releases/tags/" + tag, ct));
        if (!r.Stable || r.Tag != tag) throw ForgeException.Unsupported("Tag is not a stable release.");
        return r;
    }
    // Keep the notes independent from latest.json, which supplies the verified
    // assets for the installer. A missing history page must never block a build.
    public async Task<NotesPage> History(int page, CancellationToken ct)
    {
        var saved = NotesPage.Read(page);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(15));
        using var r = await Open($"{Api}{Repo}/releases?per_page={NotesPage.PageSize}&page={page}", limit.Token, saved?.ETag);
        if (r.StatusCode == HttpStatusCode.NotModified && saved != null) return saved;
        await r.Content.LoadIntoBufferAsync(12 * 1024 * 1024, limit.Token);
        var releases = Decode<Release[]>(await r.Content.ReadAsStringAsync(limit.Token));
        var notes = NotesPage.From(releases, r.Headers.ETag?.ToString());
        try { Store.Write(NotesPage.PathFor(page), notes); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* Still display the online copy. */ }
        return notes;
    }
    public static void ValidateInstructions(string instructions, string skia)
    {
        string[] required = ["Visual Studio Community 2022","10.0.26100.0","-DCMAKE_BUILD_TYPE=RelWithDebInfo",
            "-DLAF_BACKEND=skia","-DSKIA_LIBRARY_DIR=" ,@"out\Release-x64\skia.lib","-G Ninja","ninja aseprite","aseprite-m124"];
        if (skia != "m124-08a5439a6b" || required.Any(s => !instructions.Contains(s, StringComparison.Ordinal)))
            throw ForgeException.Unsupported("Unrecognized Windows build instructions or Skia revision: " + skia);
    }
    public async Task<Recipe> Resolve(Release r, CancellationToken ct)
    {
        if (!r.Stable || Release.Parse(r.Tag) is not { Major: 1, Minor: 3 }) throw ForgeException.Unsupported(r.Tag);
        var source = r.Get($"Aseprite-{r.Tag}-Source.zip", Repo);
        var install = await Metadata(Raw + Repo + "/" + r.Tag + "/INSTALL.md", ct);
        using var laf = JsonDocument.Parse(await Metadata(Api + Repo + "/contents/laf?ref=" + r.Tag, ct));
        string sha = laf.RootElement.GetProperty("sha").GetString() ?? "";
        if (!Regex.IsMatch(sha, "^[0-9a-f]{40}$")) throw ForgeException.Unsupported("Missing laf commit.");
        string pinned = (await Metadata(Raw + "aseprite/laf/" + sha + "/misc/skia-tag.txt", ct)).Trim();
        ValidateInstructions(install, pinned);
        const string skRepo = "aseprite/skia";
        var sk = Decode<Release>(await Metadata(Api + skRepo + "/releases/tags/" + pinned, ct));
        if (sk.Draft || sk.Prerelease || sk.Tag != pinned) throw ForgeException.Unsupported(sk.Tag);
        var asset = sk.Get("Skia-Windows-Release-x64.zip", skRepo);
        // This 2024 asset predates digests in GitHub's API. Pin our verified copy to this exact tag.
        const string known = "sha256:5a371a4b2819bb4eb96e36cd75fa623585e1d5477e253a970302b6f2471b6934";
        if (asset.Digest != null && !known.Equals(asset.Digest, StringComparison.OrdinalIgnoreCase)) throw ForgeException.Unsupported("Skia digest changed.");
        return new(r, source, pinned, asset with { Digest = known });
    }
    public async Task<Asset> Portable(bool cmake, CancellationToken ct)
    {
        string repo = cmake ? "Kitware/CMake" : "ninja-build/ninja";
        var r = await Latest(ct, repo);
        return r.Get(cmake ? $"cmake-{r.Number}-windows-x86_64.zip" : "ninja-win.zip", repo);
    }
}
