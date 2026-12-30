using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NoGamingLog.Core;

/// <summary>Ein archivierter Stand (Datei unter archiv/).</summary>
public sealed record ArchiveInfo(string Path, DateTime Timestamp, string? Label)
{
    public override string ToString() =>
        $"{Timestamp:dd.MM.yyyy HH:mm}" + (Label is null ? "" : $" – {Label.Replace('-', ' ')}");
}

/// <summary>Speichert den Stand als JSON in einem (git-ignorierten) Datenordner.</summary>
public sealed partial class LogStore(string directory)
{
    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    [GeneratedRegex(@"^gaming-log-(?<ts>\d{4}-\d{2}-\d{2}-\d{6})(?:-(?<label>.+))?\.json$")]
    private static partial Regex ArchiveName();

    public string Directory { get; } = directory;
    public string FilePath => Path.Combine(Directory, "gaming-log.json");
    string ArchiveDirectory => Path.Combine(Directory, "archiv");

    /// <summary>Datei, an der dieses Repo erkannt wird. Ein fremdes .git/.slnx weiter oben zählt nicht.</summary>
    const string RepoMarker = "NoGamingLog.slnx";

    /// <summary>
    /// Sucht ab dem Programmordner nach oben dieses Repo (<c>NoGamingLog.slnx</c>) und nutzt dessen data/-Ordner,
    /// sonst %LocalAppData%/NoGamingLog.
    /// </summary>
    public static string ResolveDataDirectory() => ResolveDataDirectory(AppContext.BaseDirectory);

    public static string ResolveDataDirectory(string startDirectory)
    {
        for (var dir = new DirectoryInfo(startDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, RepoMarker)))
                return Path.Combine(dir.FullName, "data");
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NoGamingLog");
    }

    public LogDocument Load() => File.Exists(FilePath) ? LoadFile(FilePath) : LogDocument.CreateDefault();

    /// <summary>
    /// Lädt den Stand. Ist die Datei nicht lesbar, wird sie als Sicherung kopiert und der neueste lesbare
    /// Archivstand (sonst ein leeres Dokument) verwendet. <paramref name="warning"/> beschreibt dann, was passiert ist.
    /// </summary>
    public LogDocument LoadOrRecover(out string? warning)
    {
        warning = null;
        try { return Load(); }
        catch (Exception ex)
        {
            string? backup = Path.Combine(Directory, $"gaming-log-defekt-{DateTime.Now:yyyy-MM-dd-HHmmss}.json");
            try { File.Copy(FilePath, backup, overwrite: false); }
            catch { backup = null; }

            LogDocument? doc = null;
            ArchiveInfo? from = null;
            foreach (var a in ListArchives())
            {
                try { doc = LoadFile(a.Path); from = a; break; }
                catch { /* nächster Stand */ }
            }

            warning = "Die gespeicherten Daten sind nicht lesbar (" + ex.Message + "). "
                + (backup is null ? "" : $"Die Datei wurde gesichert als {Path.GetFileName(backup)}. ")
                + (from is null ? "Es startet ein leerer Stand." : $"Geladen wurde der Archivstand vom {from}.");
            return doc ?? LogDocument.CreateDefault();
        }
    }

    public static LogDocument LoadFile(string path)
    {
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<LogDocument>(stream, Options) ?? LogDocument.CreateDefault();
    }

    public void Save(LogDocument doc) => WriteAtomic(FilePath, doc);

    string ConfigPath => Path.Combine(Directory, "config.json");

    public AppConfig LoadConfig()
    {
        if (!File.Exists(ConfigPath)) return new AppConfig();
        using var stream = File.OpenRead(ConfigPath);
        return JsonSerializer.Deserialize<AppConfig>(stream, Options) ?? new AppConfig();
    }

    public void SaveConfig(AppConfig config)
    {
        System.IO.Directory.CreateDirectory(Directory);
        var tmp = ConfigPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(config, Options));
        File.Move(tmp, ConfigPath, overwrite: true);
    }

    /// <summary>Legt eine Kopie des Stands unter archiv/ ab und gibt den Pfad zurück.</summary>
    /// <param name="label">Optionaler Zusatz im Dateinamen, z. B. „neuer-monat“.</param>
    public string Archive(LogDocument doc, DateTime now, string? label = null)
    {
        var stem = $"gaming-log-{now:yyyy-MM-dd-HHmmss}";
        if (!string.IsNullOrWhiteSpace(label))
        {
            var clean = string.Concat(label.Trim().Select(c => Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '-' : c));
            stem += "-" + clean;
        }
        // Zwei Archive in derselben Sekunde überschreiben sich nicht gegenseitig.
        var path = Path.Combine(ArchiveDirectory, stem + ".json");
        for (var n = 2; File.Exists(path); n++)
            path = Path.Combine(ArchiveDirectory, $"{stem}-{n}.json");
        WriteAtomic(path, doc);
        return path;
    }

    /// <summary>Alle archivierten Stände, neueste zuerst.</summary>
    public IReadOnlyList<ArchiveInfo> ListArchives()
    {
        if (!System.IO.Directory.Exists(ArchiveDirectory)) return [];
        var list = new List<ArchiveInfo>();
        foreach (var file in System.IO.Directory.EnumerateFiles(ArchiveDirectory, "gaming-log-*.json"))
        {
            var m = ArchiveName().Match(Path.GetFileName(file));
            if (!m.Success) continue;
            var ok = DateTime.TryParseExact(m.Groups["ts"].Value, "yyyy-MM-dd-HHmmss",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var ts);
            list.Add(new ArchiveInfo(file, ok ? ts : File.GetLastWriteTime(file),
                m.Groups["label"].Success ? m.Groups["label"].Value : null));
        }
        return list.OrderByDescending(a => a.Timestamp).ToList();
    }

    static void WriteAtomic(string path, LogDocument doc)
    {
        System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(doc, Options));
        File.Move(tmp, path, overwrite: true);
    }
}
