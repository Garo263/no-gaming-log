using System.Text.Json.Serialization;

namespace NoGamingLog.Core;

public sealed class Game : ObservableObject, IJsonOnDeserialized
{
    string _name = "", _link = "", _comment = "";
    List<string> _extras = [];
    bool _played, _completed, _aborted, _commentLocked;

    public string Name { get => _name; set => Set(ref _name, value ?? ""); }

    /// <summary>Wird beim Setzen automatisch auf die Kurzform gekürzt.</summary>
    public string Link { get => _link; set => Set(ref _link, ForumUrlCleaner.Clean(value)); }

    /// <summary>
    /// Kommentar als Forum-Markdown. Weitere Zeilen (z. B. ein [details]-Block mit Tabelle)
    /// gehören einfach dazu und werden unverändert ausgegeben.
    /// </summary>
    public string Comment { get => _comment; set => Set(ref _comment, value ?? ""); }

    /// <summary>Codes der gesetzten Zusatzfelder (z. B. ":trophy:"). Wird bei Änderung komplett ersetzt.</summary>
    public List<string> Extras { get => _extras; set => Set(ref _extras, value ?? []); }

    public bool HasExtra(string code) => _extras.Contains(code);

    public void SetExtra(string code, bool on)
    {
        if (on == HasExtra(code)) return;
        Extras = on ? [.. _extras, code] : _extras.Where(c => c != code).ToList();
    }

    /// <summary>Gesperrter Kommentar bleibt bei „Neuer Monat“ und „Neues Jahr“ erhalten.</summary>
    public bool CommentLocked { get => _commentLocked; set => Set(ref _commentLocked, value); }

    /// <summary>Update oder Neu – gilt nur für den aktuellen Monat.</summary>
    public bool Played { get => _played; set => Set(ref _played, value); }

    public bool Completed { get => _completed; set => Set(ref _completed, value); }

    public bool Aborted { get => _aborted; set => Set(ref _aborted, value); }

    /// <summary>
    /// Nur zum Einlesen älterer Dateien: früheres Details-Feld wird an den Kommentar angehängt.
    /// Wird nie geschrieben.
    /// </summary>
    [JsonPropertyName("Details")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LegacyDetails
    {
        get => null;
        set => _legacyDetails = value;
    }

    string? _legacyDetails;

    /// <summary>
    /// Hängt das frühere Details-Feld erst nach dem vollständigen Einlesen an den Kommentar,
    /// damit die Reihenfolge der JSON-Eigenschaften keine Rolle spielt.
    /// </summary>
    void IJsonOnDeserialized.OnDeserialized()
    {
        if (!string.IsNullOrWhiteSpace(_legacyDetails))
        {
            var block = ForumMarkdown.DetailsBlock(_legacyDetails);
            Comment = Comment.Length == 0 ? block : Comment + "\n" + block;
        }
        _legacyDetails = null;
    }
}
