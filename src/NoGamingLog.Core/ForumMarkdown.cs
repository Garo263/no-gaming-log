namespace NoGamingLog.Core;

public static class ForumMarkdown
{
    /// <summary>Packt rohe Tabellenzeilen in einen aufklappbaren [details]-Block (Discourse).</summary>
    public static string DetailsBlock(string rawLines)
    {
        var lines = rawLines.Replace("\r\n", "\n").Split('\n')
            .Select(l => l.TrimEnd()).Where(l => l.Length > 0);
        return "[details=\"Details anzeigen\"]\n" + string.Join("\n", lines.Select(l => "> " + l)) + "\n[/details]";
    }

    /// <summary>
    /// Macht Forum-Markdown für einen normalen Markdown-Viewer lesbar: Status-Kürzel werden zu Symbolen,
    /// [details]-Tags verschwinden und Tabellenzeilen verlieren das „> “ und stehen als eigener Block.
    /// </summary>
    public static string ForPreview(string text)
    {
        var output = new List<string>();
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd();
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith("[details") || trimmed.StartsWith("[/details]")) continue;

            if (trimmed.StartsWith('>') && trimmed.TrimStart('>').TrimStart().StartsWith('|'))
                line = trimmed.TrimStart('>').TrimStart();

            var isRow = line.TrimStart().StartsWith('|');
            var prevRow = output.Count > 0 && output[^1].TrimStart().StartsWith('|');
            if (isRow != prevRow && output.Count > 0 && output[^1].Length > 0 && line.Length > 0)
                output.Add("");
            output.Add(line);
        }

        return string.Join("\n", output)
            .Replace(ForumPostWriter.Play, "▶")
            .Replace(ForumPostWriter.Done, "🏁")
            .Replace(ForumPostWriter.Stop, "🛑")
            .Replace(":star:", "⭐");
    }
}
