# Changelog

Alle nennenswerten Änderungen stehen in dieser Datei. Das Format folgt [Keep a Changelog](https://keepachangelog.com/de/1.1.0/), die Versionen folgen [Semantic Versioning](https://semver.org/lang/de/).

## [Unreleased]

## [1.0.1] - 2026-12-30

### Geändert

- Beim ersten Start zeigt die App statt leerer Plattformen ein Beispiel: „Super Nintendo Entertainment System“ mit drei Spielen. Sind die gespeicherten Daten nicht lesbar und gibt es kein Archiv, startet sie ganz leer.

## [1.0.0] - 2026-12-30

Erster Release. Voraussetzungen: Windows und die [.NET-11-Desktop-Runtime](https://dotnet.microsoft.com/download/dotnet/11.0).

### Hinzugefügt

- Windows-Oberfläche (WPF, .NET 11) zum Pflegen des monatlichen Gaming-Logs im Forum von Nintendo-Online.de; erzeugt den Forum-Markdown (Discourse) für den Monatsbeitrag.
- Plattformen und Spiele bearbeiten; Reihenfolge der Plattformen frei, Spiele werden im Beitrag alphabetisch sortiert.
- Status ▶ Gespielt (nur für den aktuellen Monat), 🏁 Abgeschlossen und 🛑 Abgebrochen (dauerhaft); dazu frei konfigurierbare Zusatzfelder (Label und Code wie `:trophy:`).
- Kommentar je Spiel als Forum-Markdown, auch mehrzeilig mit `[details]`-Tabellen; Vorschau der Markdown-Darstellung unter der Tabelle.
- Lock (🔒): gesperrte Kommentare bleiben bei „Neuer Monat“ und „Neues Jahr“ erhalten.
- Forum-Links werden automatisch gekürzt; Link und Zwischenablage-Einfügen im Link-Dialog (🔗 in der Tabelle zeigt, ob ein Link gesetzt ist).
- „Neuer Monat“, „Neues Jahr“ (nur nicht abgeschlossene oder abgebrochene Spiele), Import eines bestehenden Beitrags und Archiv zum Ansehen und Wiederherstellen, jeweils mit automatischer Sicherung.
- Automatisches Speichern in `%LocalAppData%\NoGamingLog` (beim Start aus dem Repo im git-ignorierten Ordner `data/`); defekte Datendateien werden gesichert und es wird der neueste Archivstand geladen.
- Hell, Dunkel oder Windows-Einstellung (Fluent-Theme), Kopfband in der Farbwelt von Nintendo-Online.de, Kommentare in der Tabelle auf zwei Zeilen begrenzt.
- Eigenes Anwendungssymbol (Controller im SNES-Stil über einem Log-Blatt), Über-Fenster mit Hinweis auf das inoffizielle Fan-Projekt, Button zum Öffnen des Threads, Einstellungen für Thread-Link, Darstellung und Zusatzfelder.
- MIT-Lizenz.

[Unreleased]: https://github.com/Garo263/no-gaming-log/compare/v1.0.1...HEAD
[1.0.1]: https://github.com/Garo263/no-gaming-log/releases/tag/v1.0.1
[1.0.0]: https://github.com/Garo263/no-gaming-log/releases/tag/v1.0.0
