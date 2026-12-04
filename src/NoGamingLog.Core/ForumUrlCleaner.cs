using System.Text.RegularExpressions;

namespace NoGamingLog.Core;

public static partial class ForumUrlCleaner
{
    [GeneratedRegex(@"^https?://forum\.nintendo-online\.de/t/[^/?#]*/(?<id>\d+)(?:/(?<post>\d+))?(?:[/?#].*)?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex Topic();

    // Kurzform ohne Slug: /t/{Thema}/{Beitrag}
    [GeneratedRegex(@"^https?://forum\.nintendo-online\.de/t/(?<id>\d+)/(?<post>\d+)(?:[/?#].*)?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex NoSlug();

    /// <summary>
    /// Kürzt Forum-Links auf https://forum.nintendo-online.de/t//{Thema}/{Beitrag}
    /// (ohne Titel-Slug und ohne ?u=… usw.). Andere URLs verlieren nur Query und Fragment.
    /// </summary>
    public static string Clean(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "";
        url = url.Trim();

        // Zwei Zahlen: Ist die erste größer, sind es Thema und Beitrag. Sonst ist die erste ein Zahlen-Slug (z. B. /t/2026/453112).
        var m = NoSlug().Match(url);
        var noSlug = m.Success
            && long.TryParse(m.Groups["id"].Value, out var topic)
            && long.TryParse(m.Groups["post"].Value, out var post)
            && topic > post;
        if (!noSlug) m = Topic().Match(url);
        if (m.Success)
        {
            var result = $"https://forum.nintendo-online.de/t//{m.Groups["id"].Value}";
            return m.Groups["post"].Success ? $"{result}/{m.Groups["post"].Value}" : result;
        }

        var cut = url.IndexOfAny(['?', '#']);
        return cut >= 0 ? url[..cut] : url;
    }
}
