using System.Text.RegularExpressions;

namespace SpriteForge.Core;

public sealed record NotesPage(ReleaseNote[] Items, bool HasMore, string? ETag)
{
    public const int PageSize = 30;
    internal static string PathFor(int page) => page is > 0 and <= 100
        ? Path.Combine(Paths.Root, $"notes-{page}.json") : throw new ArgumentOutOfRangeException(nameof(page));

    public static NotesPage From(Release[] releases, string? etag) =>
        new(ReleaseNote.Merge(releases.Where(r => r is { Stable: true }).Select(ReleaseNote.From)),
            releases.Length == PageSize, etag);

    public static NotesPage? Read(int page)
    {
        string file = PathFor(page);
        try
        {
            if (!File.Exists(file) || new FileInfo(file).Length > 12 * 1024 * 1024) return null;
            var data = Store.Read<NotesPage>(file);
            return data?.Items is { Length: <= PageSize } &&
                data.Items.All(n => n != null && Release.Parse(n.Tag) != null) ? data : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { return null; }
    }
}

public sealed record ReleaseNote(string Tag, DateTimeOffset? Date, string? Text)
{
    public static ReleaseNote From(Release r) => new(r.Tag, r.PublishedAt, r.Body);
    public static ReleaseNote[] Merge(IEnumerable<ReleaseNote> notes) => notes
        .Where(n => Release.Parse(n.Tag) != null)
        .GroupBy(n => Release.Parse(n.Tag))
        .OrderByDescending(g => g.Key)
        .Select(g => g.FirstOrDefault(n => !string.IsNullOrWhiteSpace(n.Text)) ?? g.First()).ToArray();
}

public sealed record NoteLine(string Text, bool Heading = false, bool Bullet = false, bool Nested = false);

// Notes are untrusted Markdown. Produce text only. Never load remote images,
// interpret XAML/HTML, or create links using a URL supplied in a release body.
public static class NoteFormatter
{
    const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    static readonly Regex Link = new(@"!?\[([^\]\r\n]*)\]\([^\)\r\n]+\)", Options);
    static readonly Regex Url = new(@"https://github\.com/aseprite/aseprite/(pull|issues)/(\d+)", Options);
    static readonly Regex Emphasis = new(@"\*([^*\r\n]+)\*", Options);
    static readonly Regex Heading = new(@"^#{1,6}\s+", Options);
    static readonly Regex Bullet = new(@"^[-*+]\s+", Options);
    static readonly Regex Tags = new(@"</?[a-zA-Z][^>]*>", Options);

    public static IEnumerable<NoteLine> Lines(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) yield break;
        var body = markdown.Length > 100_000 ? markdown[..100_000] : markdown;
        int rows = 0;
        foreach (var raw in body.Split('\n'))
        {
            string text = raw.Trim();
            if (text is "" or "---" or "***" || text.StartsWith("```")) continue;
            bool heading = Heading.IsMatch(text), bullet = Bullet.IsMatch(text);
            bool nested = bullet && char.IsWhiteSpace(raw[0]);
            text = Bullet.Replace(Heading.Replace(text, ""), "");
            text = Link.Replace(Tags.Replace(text, ""), "$1");
            text = Url.Replace(text, "#$2").Replace("**", "").Replace("`", "");
            text = System.Net.WebUtility.HtmlDecode(Emphasis.Replace(text, "$1")).Trim();
            if (text.Length == 0) continue;
            yield return new(text, heading, bullet, nested);
            if (++rows == 400) break;
        }
        if (rows == 400 || body.Length != markdown.Length) yield return new("Open the release on GitHub for the remaining notes.");
    }

    public static string Preview(string? markdown, int count) =>
        string.Join("\n", Lines(markdown).Where(line => !line.Heading).Take(count).Select(line => line.Text));
}
