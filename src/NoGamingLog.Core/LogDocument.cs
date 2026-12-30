using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace NoGamingLog.Core;

public sealed class LogDocument : ObservableObject
{
    string _other = "";

    public ObservableCollection<Platform> Platforms { get; set; } = [];

    /// <summary>Freitext-Abschnitt „Außerdem“.</summary>
    public string Other { get => _other; set => Set(ref _other, value ?? ""); }

    /// <summary>Wird bei jeder Änderung an Dokument, Plattformen oder Spielen ausgelöst.</summary>
    public event EventHandler? Changed;

    /// <summary>Beispielstand für den ersten Start, solange noch nichts gespeichert ist.</summary>
    public static LogDocument CreateDefault()
    {
        var snes = new Platform { Name = "Super Nintendo Entertainment System" };
        snes.Games.Add(new Game { Name = "Super Mario World", Played = true, Comment = "Welt 4 abgeschlossen" });
        snes.Games.Add(new Game { Name = "Super Metroid", Completed = true });
        snes.Games.Add(new Game
        {
            Name = "The Legend of Zelda: A Link to the Past", Played = true, Aborted = true,
            Comment = "Der Eistempel hat mich gebrochen",
        });

        var doc = new LogDocument();
        doc.Platforms.Add(snes);
        return doc;
    }

    /// <summary>
    /// Neuer Monat: setzt alle ▶-Markierungen zurück und leert Kommentare, die nicht gesperrt sind.
    /// „Fertig“/„Abgebrochen“ bleiben.
    /// </summary>
    public void StartNewMonth()
    {
        foreach (var g in Platforms.SelectMany(p => p.Games))
        {
            g.Played = false;
            if (!g.CommentLocked) g.Comment = "";
        }
    }

    /// <summary>
    /// Neues Jahr: übernimmt nur Spiele, die weder abgeschlossen noch abgebrochen sind (ohne ▶-Markierung),
    /// behält Plattformen samt Reihenfolge, leert aber alle nicht gesperrten Kommentare und „Außerdem“.
    /// </summary>
    public LogDocument CreateNextYear()
    {
        var next = new LogDocument();
        foreach (var p in Platforms)
        {
            var np = new Platform { Name = p.Name };
            foreach (var g in p.Games.Where(g => !g.Completed && !g.Aborted))
                np.Games.Add(new Game
                {
                    Name = g.Name,
                    Link = g.Link,
                    CommentLocked = g.CommentLocked,
                    Extras = [.. g.Extras],
                    Comment = g.CommentLocked ? g.Comment : "",
                });
            next.Platforms.Add(np);
        }
        return next;
    }

    /// <summary>Verdrahtet die Änderungsverfolgung; nach dem Laden oder Importieren aufrufen.</summary>
    public void Attach()
    {
        if (!_attached)
        {
            _attached = true;
            PropertyChanged += OnItemChanged;
            Platforms.CollectionChanged += OnCollectionChanged;
        }
        Sync();
    }

    bool _attached;
    readonly HashSet<Platform> _attachedPlatforms = [];
    readonly HashSet<Game> _attachedGames = [];

    /// <summary>
    /// Gleicht die Handler mit dem aktuellen Inhalt ab. Das deckt auch Clear() (Reset ohne OldItems) ab
    /// und macht wiederholtes Attach() unschädlich.
    /// </summary>
    void Sync()
    {
        foreach (var p in _attachedPlatforms.Where(p => !Platforms.Contains(p)).ToList())
        {
            p.PropertyChanged -= OnItemChanged;
            p.Games.CollectionChanged -= OnCollectionChanged;
            _attachedPlatforms.Remove(p);
        }
        foreach (var p in Platforms)
            if (_attachedPlatforms.Add(p))
            {
                p.PropertyChanged += OnItemChanged;
                p.Games.CollectionChanged += OnCollectionChanged;
            }

        var games = Platforms.SelectMany(p => p.Games).ToHashSet();
        foreach (var g in _attachedGames.Where(g => !games.Contains(g)).ToList())
        {
            g.PropertyChanged -= OnItemChanged;
            _attachedGames.Remove(g);
        }
        foreach (var g in games)
            if (_attachedGames.Add(g)) g.PropertyChanged += OnItemChanged;
    }

    void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Sync();
        Raise();
    }

    void OnItemChanged(object? sender, PropertyChangedEventArgs e) => Raise();

    void Raise() => Changed?.Invoke(this, EventArgs.Empty);
}
