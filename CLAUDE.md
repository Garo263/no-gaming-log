# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Zweck

Tool zum Pflegen des jährlich fortlaufenden Gaming-Logs im Forum Nintendo-Online.de (Thread „Gaming-Log 2026“, ein Beitrag pro Monat). Das Tool erzeugt den Forum-Markdown (Discourse) für den Monatsbeitrag.

## Befehle

Ziel ist .NET 11 (`net11.0`, die App `net11.0-windows`, WPF).

```
dotnet build NoGamingLog.slnx
dotnet test tests/NoGamingLog.Tests
dotnet test tests/NoGamingLog.Tests --filter "FullyQualifiedName~ParserWriterTests.RoundTripKeepsContent"   # einzelner Test
dotnet run --project src/NoGamingLog.App
```

## Architektur

- `src/NoGamingLog.Core` – gesamte Logik ohne UI-Abhängigkeit:
  - Modell `LogDocument` → `Platform` → `Game` (alle `INotifyPropertyChanged`). `LogDocument.Attach()` verdrahtet die Änderungsverfolgung und löst `Changed` bei jeder verschachtelten Änderung aus; das löst den Autosave der App aus. `Attach()` muss nach Laden/Import aufgerufen werden.
  - `ForumPostWriter` erzeugt den Beitrag, `ForumPostParser` liest einen bestehenden Beitrag ein (Import). Beide müssen zueinander passen; `RoundTripKeepsContent` sichert das ab.
  - `ForumUrlCleaner` kürzt Forum-Links auf `https://forum.nintendo-online.de/t//{Thema}/{Beitrag}`. `Game.Link` ruft ihn im Setter auf, Links sind also immer bereits gekürzt.
  - `LogStore` speichert als JSON in `data/` (im Repo-Root, per `.gitignore` ignoriert; gefunden wird es über `NoGamingLog.slnx` oberhalb des Programmordners). `data/archiv/` enthält Sicherungen vor „Neuer Monat“ und vor Import.
  - `LogDocument.CreateNextYear()` (Jahreswechsel) übernimmt nur Spiele ohne 🏁/🛑, setzt ▶ zurück, leert alle Kommentare ohne Lock (`Game.CommentLocked`) und „Außerdem“, behält Plattformen. `StartNewMonth()` setzt ▶ zurück und leert ebenfalls alle ungesperrten Kommentare. Archivdateien heißen `gaming-log-<Zeitstempel>[-<label>].json`; `LogStore.ListArchives()` liest sie.
  - Der Kommentar ist reines Forum-Markdown, auch mehrzeilig. Folgezeilen eines Listenpunkts (z. B. ein `[details]`-Block mit Tabelle) gehören für den Parser zum Kommentar; beginnt der Kommentar mit `[details`, `>` oder `|`, schreibt der Writer ihn ohne Pfeil in die nächste Zeile. Leerzeilen im Kommentar entfallen. `Game.LegacyDetails` liest nur das frühere Feld `Details` aus alten JSON-Dateien und hängt es an den Kommentar an. `ForumMarkdown.ForPreview` macht Beitrags-Markdown für den Viewer lesbar (Status-Icons, Tabellen).
  - Zusatzfelder: `AppConfig.ExtraFields` (Label + Code wie `:trophy:`) liegt in `data/config.json`. Gesetzte Codes stehen pro Spiel in `Game.Extras`, der Writer schreibt sie nach den drei festen Status-Kürzeln (Reihenfolge laut Konfiguration). Der Parser behält jedes unbekannte `:code:` am Zeilenanfang als Extra, auch ohne Konfiguration. `ForumMarkdown.ForPreview` löst sie bewusst nicht in Symbole auf.
- `src/NoGamingLog.App` – WPF-Oberfläche (`MainWindow`, Code-behind, kein MVVM-Framework). `TextInputWindow` (Eingabedialog), `ArchiveWindow` (Archiv ansehen/wiederherstellen) und `SettingsWindow` (Zusatzfelder und Thread-Link; `AppConfig.ThreadUrl`) und `AboutWindow` sind im Code gebaut. Name, GitHub-Nutzer und Repo-URL stehen in `AppInfo`; der Produktname „Nintendo-Online Gaming-Log“ steht auch in der csproj und im Fenstertitel. Das Projekt ist ein inoffizielles Fan-Tool (kein Teil von Nintendo-Online.de), das About-Fenster sagt das ausdrücklich. Die Spalten der Zusatzfelder entstehen zur Laufzeit in `MainWindow.ReloadExtraColumns`. Markdown-Ansichten nutzen `Markdig.Wpf` (`MarkdownViewer`).
- Anwendungssymbol: Quelle ist die Vektorzeichnung `src/NoGamingLog.App/Assets/AppIcon.xaml` (eigene Gestaltung: SNES-artiger Controller über einem Log-Blatt; bewusst kein Logo von Nintendo-Online.de oder Nintendo). `Assets/app.ico` (Exe-Symbol, Fenster-Symbol über `App.OnStartup`) wird daraus mit `dotnet run --project tools/IconGen -- src/NoGamingLog.App/Assets/AppIcon.xaml src/NoGamingLog.App/Assets/app.ico` neu erzeugt; `tools/IconGen` gehört nicht zur Lösung. Mit zwei weiteren Argumenten (`docs/icon.png docs/social-preview.png`) erzeugt es auch das README-Bild und das Social-Preview-Bild für GitHub (1280 x 640; lässt sich nur von Hand unter Settings → Social preview hochladen). Das About-Fenster zeigt die Vektorversion groß.
- Darstellung: `ThemeService` setzt `Application.ThemeMode` (Fluent-Theme von WPF, Hell/Dunkel/Windows-Einstellung; `AppConfig.Theme`, in den Einstellungen wählbar; die Warnung WPF0001 ist in der csproj stumm geschaltet) und legt die Markenfarben (Grün, Gold, Creme) als dynamische Ressourcen ab (`HeaderBackgroundBrush`, `MutedBrush`, `LineBrush` usw.). Eigene Flächen nutzen diese Schlüssel per `DynamicResource`, keine festen Farben wie `Gray`. Die Link-Spalte der Tabelle ist nur ein 🔗-Hinweis, der Link wird in `LinkWindow` gesetzt; Kommentare sind in der Tabelle auf zwei Zeilen begrenzt (`OneLineConverter`, voller Text im Feld unten).
- Hinweis: Läuft die App noch, ist ihre `.exe` gesperrt. Zum Prüfen dann mit `dotnet build src/NoGamingLog.App -p:OutDir=<anderer Ordner>/` bauen.

## Repository

- Lizenz: MIT (`LICENSE`, Copyright „Garo263“).
- Releases: SemVer, Version in `<Version>` der App-csproj, Änderungen im `CHANGELOG.md` (Keep a Changelog; jeder PR trägt unter `[Unreleased]` ein). Ein Release-PR benennt `[Unreleased]` in `[x.y.z] - Datum` um (Datum = geplanter Release-Tag, vor dem Merge prüfen), legt darüber ein neues leeres `## [Unreleased]` an, ergänzt die Link-Referenz `[x.y.z]: …/releases/tag/vx.y.z`, stellt den Vergleichslink von `[Unreleased]` auf `vx.y.z...HEAD` und hebt `<Version>` an; nach dem Merge durch den Maintainer kommt der Tag `vx.y.z` auf den Merge-Commit und ein GitHub Release mit dem Changelog-Text und dem Windows-ZIP (`dotnet publish src/NoGamingLog.App -c Release -r win-x64 --self-contained false`, benötigt die .NET-11-Desktop-Runtime). Außerhalb des Repos legt die App ihre Daten unter `%LocalAppData%\NoGamingLog` ab (`LogStore.ResolveDataDirectory`); als Repo zählt nur ein Elternordner der exe mit `NoGamingLog.slnx`, ein fremdes `.git` oder eine andere `.slnx` weiter oben wird ignoriert.
- GitHub-Repo `Garo263/no-gaming-log`: PRs dürfen nur Collaborators erstellen (`pull_request_creation_policy=collaborators_only`). Aktuell erstellt nur der Maintainer PRs, weitere Personen können später als Collaborators dazukommen. PRs freigibt und mergt ausschließlich der Maintainer (Claude mergt nie). Änderungen an `main` sollen nur über PRs laufen; Branch-Schutz/Rulesets gehen erst, wenn das Repo öffentlich ist (oder mit GitHub Pro).

## Fachliche Regeln (aus dem Forumsformat)

- Status-Symbole: `:play_button:` (Update oder Neu, **nur für den aktuellen Monat**), `:chequered_flag:` (abgeschlossen) und `:stop_sign:` (abgebrochen) bleiben dauerhaft. Sie können kombiniert werden, Reihenfolge im Text: play, flag, stop. „Neuer Monat“ setzt daher `Played` zurück (und leert ungesperrte Kommentare), 🏁/🛑 bleiben.
- Spiele sind innerhalb einer Plattform alphabetisch sortiert (ohne Beachtung der Groß-/Kleinschreibung, z. B. „the Berlin Apartment“ unter T). Die Reihenfolge der Plattformen ist frei wählbar und wird in der App festgelegt.
- Zeilenformat: `* <Status> [Titel](Link) → Kommentar`, Link und Kommentar sind optional. Der Parser akzeptiert auch `->`, der Writer schreibt `→`.
- Der Link zeigt meist in den Sammelthread für Durchspielberichte (Thread 24207), manchmal in den Thread des Spiels.
- Zusatztabellen (Pokémon TCG Pocket) stehen einfach im Kommentar (als `[details="Details anzeigen"]`-Block mit `> `-Präfix) und werden mit einem Lock über Monats- und Jahreswechsel gerettet.
- Ein Stern oder ähnliche Zeichen im Spielnamen (`:star:`) gehören zum Namen.
