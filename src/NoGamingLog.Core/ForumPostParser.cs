using System.Text.RegularExpressions;

namespace NoGamingLog.Core;

/// <summary>Liest einen bestehenden Monatsbeitrag (Forum-Markdown) in ein <see cref="LogDocument"/> ein.</summary>
public static partial class ForumPostParser
{
    [GeneratedRegex(@"^\s*[*\-]\s+(?<rest>.*)$")]
    private static partial Regex Bullet();

    [GeneratedRegex(@"^:(?<s>[a-z0-9_+\-]+):")]
    private static partial Regex Status();

    // Linktext darf einfach verschachtelte [..] enthalten und maskierte \[ \] (so schreibt sie der Writer).
    [GeneratedRegex(@"^\[(?<text>(?:\\.|[^\[\]\\]|\[[^\[\]]*\])+)\]\((?<url>[^)\s]+)\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"^\s*[*\-]\s")]
    private static partial Regex BulletLike();

    /// <summary>Codes, die zum Spielnamen gehören (z. B. ein Stern) und nie als Zusatzfeld gelesen werden.</summary>
    static readonly HashSet<string> NameCodes = [":star:"];

    public static LogDocument Parse(string text)
    {
        var doc = new LogDocument();
        Platform? current = null;
        Game? last = null;
        var inOther = false;
        var other = new List<string>();

        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd();

            if (line.StartsWith("## "))
            {
                var name = line[3..].Trim();
                last = null;
                if (name.Equals("Außerdem", StringComparison.OrdinalIgnoreCase))
                {
                    inOther = true;
                    current = null;
                }
                else
                {
                    inOther = false;
                    current = new Platform { Name = name };
                    doc.Platforms.Add(current);
                }
                continue;
            }

            if (inOther)
            {
                if (line.Trim() != "---") other.Add(line);
                continue;
            }

            if (current == null) continue;

            // Leerzeile oder Trennlinie beendet den Kommentar des letzten Spiels.
            if (line.Trim().Length == 0 || line.Trim() == "---")
            {
                last = null;
                continue;
            }

            // Ein eingerückter Listenpunkt unter einem Spiel gehört zu dessen Kommentar (der Writer rückt ihn ein).
            var m = Bullet().Match(line);
            if (m.Success && !(last != null && char.IsWhiteSpace(line[0])))
            {
                last = ParseGame(m.Groups["rest"].Value);
                current.Games.Add(last);
            }
            else if (last != null)
            {
                // Folgezeile (z. B. [details]-Block mit Tabelle) gehört zum Kommentar des letzten Spiels.
                line = UnindentBullet(line);
                last.Comment = last.Comment.Length == 0 ? line.TrimStart() : last.Comment + "\n" + line;
            }
        }

        doc.Other = string.Join("\n", other).Trim();
        return doc;
    }

    /// <summary>Nimmt die zwei Leerzeichen zurück, die der Writer vor Listenpunkten im Kommentar einfügt.</summary>
    static string UnindentBullet(string line) =>
        line.StartsWith("  ") && BulletLike().IsMatch(line[2..]) ? line[2..] : line;

    static Game ParseGame(string rest)
    {
        var game = new Game();
        rest = rest.TrimStart();

        while (Status().Match(rest) is { Success: true } s && !NameCodes.Contains(s.Value))
        {
            switch (s.Groups["s"].Value)
            {
                case "play_button": game.Played = true; break;
                case "chequered_flag": game.Completed = true; break;
                case "stop_sign": game.Aborted = true; break;
                default: game.SetExtra(s.Value, true); break; // Zusatzfeld, z. B. :trophy:
            }
            rest = rest[s.Length..].TrimStart();
        }

        string remainder;
        if (Link().Match(rest) is { Success: true } l)
        {
            game.Name = l.Groups["text"].Value.Replace(@"\[", "[").Replace(@"\]", "]");
            game.Link = l.Groups["url"].Value;
            remainder = rest[l.Length..];
        }
        else
        {
            var idx = rest.IndexOf('→');
            var arrow = rest.IndexOf("->", StringComparison.Ordinal);
            if (arrow >= 0 && (idx < 0 || arrow < idx)) idx = arrow;
            game.Name = (idx < 0 ? rest : rest[..idx]).Trim().Replace(@"-\>", "->"); // -\> maskiert einen Pfeil im Namen
            remainder = idx < 0 ? "" : rest[idx..];
        }

        remainder = remainder.Trim();
        if (remainder.StartsWith("->")) remainder = remainder[2..];
        else if (remainder.StartsWith('→')) remainder = remainder[1..];
        game.Comment = remainder.Trim();
        return game;
    }
}
