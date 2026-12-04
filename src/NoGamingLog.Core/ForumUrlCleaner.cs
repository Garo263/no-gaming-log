using System.Text.RegularExpressions;

namespace NoGamingLog.Core;

public static partial class ForumUrlCleaner
{
    [GeneratedRegex(@"^https?://forum\.nintendo-online\.de/t/[^/?#]*/(?<id>\d+)(?:/(?<post>\d+))?(?:[/?#].*)?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex Topic();

    /// <summary>
    /// Kürzt Forum-Links auf https://forum.nintendo-online.de/t//{Thema}/{Beitrag}
    /// (ohne Titel-Slug und ohne ?u=… usw.). Andere URLs verlieren nur Query und Fragment.
    /// </summary>
    public static string Clean(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "";
        url = url.Trim();

        var m = Topic().Match(url);
        if (m.Success)
        {
            var result = $"https://forum.nintendo-online.de/t//{m.Groups["id"].Value}";
            return m.Groups["post"].Success ? $"{result}/{m.Groups["post"].Value}" : result;
        }

        var cut = url.IndexOfAny(['?', '#']);
        return cut >= 0 ? url[..cut] : url;
    }
}
