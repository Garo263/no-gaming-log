using System.Text;

namespace NoGamingLog.Core;

public static class ForumPostWriter
{
    public const string Play = ":play_button:";
    public const string Done = ":chequered_flag:";
    public const string Stop = ":stop_sign:";

    /// <param name="extraOrder">Reihenfolge der Zusatzfelder (aus der Konfiguration); unbekannte Codes kommen zuletzt.</param>
    public static string Write(LogDocument doc, IReadOnlyList<ExtraField>? extraOrder = null)
    {
        var sb = new StringBuilder();
        sb.Append("Legende:\n")
          .Append(Play).Append(" Update oder Neu\n")
          .Append(Done).Append(" Abgeschlossen\n")
          .Append(Stop).Append(" Abgebrochen\n\n");

        foreach (var platform in doc.Platforms.Where(p => p.Games.Count > 0))
        {
            sb.Append("---\n\n## ").Append(platform.Name).Append("\n\n");
            foreach (var g in platform.Games.OrderBy(g => g.Name, StringComparer.InvariantCultureIgnoreCase))
                WriteGame(sb, g, extraOrder);
            sb.Append('\n');
        }

        if (!string.IsNullOrWhiteSpace(doc.Other))
            sb.Append("---\n\n## Außerdem\n").Append(doc.Other.Trim()).Append('\n');

        return sb.ToString().TrimEnd() + "\n";
    }

    static bool IsBulletLike(string line)
    {
        var t = line.TrimStart();
        return t.Length > 1 && t[0] is '*' or '-' && char.IsWhiteSpace(t[1]);
    }

    static void WriteGame(StringBuilder sb, Game g, IReadOnlyList<ExtraField>? extraOrder)
    {
        sb.Append("* ");
        var any = false;
        if (g.Played) { sb.Append(Play); any = true; }
        if (g.Completed) { sb.Append(Done); any = true; }
        if (g.Aborted) { sb.Append(Stop); any = true; }

        var codes = extraOrder?.Select(f => f.Code).ToList() ?? [];
        foreach (var code in g.Extras.Distinct().OrderBy(c => codes.IndexOf(c) is var i and >= 0 ? i : int.MaxValue))
        {
            sb.Append(code);
            any = true;
        }
        if (any) sb.Append(' ');

        sb.Append(string.IsNullOrEmpty(g.Link)
            ? g.Name.Replace("->", @"-\>") // sonst hielte der Parser den Rest für den Kommentar
            : $"[{g.Name.Replace("[", @"\[").Replace("]", @"\]")}]({g.Link})");
        // Leerzeilen im Kommentar entfallen, weil eine Leerzeile den Listenpunkt im Beitrag beenden würde.
        var lines = g.Comment.Replace("\r\n", "\n").Split('\n')
            .Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToList();
        if (lines.Count == 0) { sb.Append('\n'); return; }

        // Listenpunkte im Kommentar werden eingerückt, sonst läse der Parser (und das Forum) sie als neue Spiele.
        for (var i = 1; i < lines.Count; i++)
            if (IsBulletLike(lines[i])) lines[i] = "  " + lines[i];

        // Blöcke wie [details] oder Tabellen beginnen in der nächsten Zeile, normaler Text hinter dem Pfeil.
        var first = lines[0].TrimStart();
        if (first.StartsWith("[details") || first.StartsWith('>') || first.StartsWith('|'))
            sb.Append('\n').Append(string.Join("\n", lines));
        else
            sb.Append(" → ").Append(string.Join("\n", lines));
        sb.Append('\n');
    }
}
