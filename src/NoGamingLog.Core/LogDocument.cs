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

    public static LogDocument CreateDefault()
    {
        var doc = new LogDocument();
        foreach (var name in new[]
        {
            "Game Boy (Nintendo Classics)", "Mobile", "Nintendo 64 (Nintendo Classics)",
            "Nintendo Entertainment System (Nintendo Classics)", "Nintendo Switch", "Nintendo Switch 2", "PC",
        })
            doc.Platforms.Add(new Platform { Name = name });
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
        PropertyChanged += OnItemChanged;
        Platforms.CollectionChanged += OnPlatformsChanged;
        foreach (var p in Platforms) AttachPlatform(p);
    }

    void AttachPlatform(Platform p)
    {
        p.PropertyChanged += OnItemChanged;
        p.Games.CollectionChanged += OnGamesChanged;
        foreach (var g in p.Games) g.PropertyChanged += OnItemChanged;
    }

    void DetachPlatform(Platform p)
    {
        p.PropertyChanged -= OnItemChanged;
        p.Games.CollectionChanged -= OnGamesChanged;
        foreach (var g in p.Games) g.PropertyChanged -= OnItemChanged;
    }

    void OnPlatformsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (Platform p in e.OldItems) DetachPlatform(p);
        if (e.NewItems != null) foreach (Platform p in e.NewItems) AttachPlatform(p);
        Raise();
    }

    void OnGamesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (Game g in e.OldItems) g.PropertyChanged -= OnItemChanged;
        if (e.NewItems != null) foreach (Game g in e.NewItems) g.PropertyChanged += OnItemChanged;
        Raise();
    }

    void OnItemChanged(object? sender, PropertyChangedEventArgs e) => Raise();

    void Raise() => Changed?.Invoke(this, EventArgs.Empty);
}
