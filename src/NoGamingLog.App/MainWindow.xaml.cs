using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using NoGamingLog.Core;

namespace NoGamingLog.App;

public partial class MainWindow : Window
{
    readonly LogStore _store = new(LogStore.ResolveDataDirectory());
    readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(800) };
    LogDocument _doc = null!;
    AppConfig _config = new();
    readonly List<DataGridColumn> _extraColumns = [];

    public MainWindow()
    {
        InitializeComponent();
        _saveTimer.Tick += (_, _) => Save();
        try { _config = _store.LoadConfig(); }
        catch (Exception ex) { StatusText.Text = "Konfiguration nicht lesbar: " + ex.Message; }
        ReloadExtraColumns();
        LoadDocument(_store.LoadOrRecover(out var warning));
        StatusText.Text = warning ?? $"Daten: {_store.FilePath}";
        if (warning != null)
            MessageBox.Show(warning, AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    // ---------- Zusatzfelder ----------

    /// <summary>Baut für jedes konfigurierte Zusatzfeld eine Häkchen-Spalte (vor der Lock-Spalte).</summary>
    void ReloadExtraColumns()
    {
        foreach (var c in _extraColumns) GamesGrid.Columns.Remove(c);
        _extraColumns.Clear();

        var index = 3; // nach Gespielt / Fertig / Abgebr.
        foreach (var field in _config.ExtraFields)
        {
            var check = new FrameworkElementFactory(typeof(CheckBox));
            check.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
            check.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            check.SetValue(TagProperty, field.Code);
            check.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, new Binding(nameof(Game.Extras))
            {
                Converter = ExtraFlagConverter.Instance,
                ConverterParameter = field.Code,
                Mode = BindingMode.OneWay,
            });
            check.AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler(OnExtraClick));

            // Der Tooltip hängt am Kopfinhalt; ein eigener HeaderStyle würde den Fluent-Stil (Dark Mode) ersetzen.
            var column = new DataGridTemplateColumn
            {
                Header = new TextBlock { Text = field.Label, ToolTip = $"Code im Beitrag: {field.Code}" },
                CellTemplate = new DataTemplate { VisualTree = check },
            };
            GamesGrid.Columns.Insert(index++, column);
            _extraColumns.Add(column);
        }
    }

    void OnExtraClick(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { Tag: string code, DataContext: Game g } box) g.SetExtra(code, box.IsChecked == true);
    }

    string ThreadUrl => string.IsNullOrWhiteSpace(_config.ThreadUrl) ? AppConfig.DefaultThreadUrl : _config.ThreadUrl;

    void OnOpenThread(object sender, RoutedEventArgs e)
    {
        try { AppInfo.OpenUrl(ThreadUrl); }
        catch (Exception ex) { StatusText.Text = "Thread konnte nicht geöffnet werden: " + ex.Message; }
    }

    void OnAbout(object sender, RoutedEventArgs e) =>
        new AboutWindow(this, _store.Directory, ThreadUrl).ShowDialog();

    void OnSettings(object sender, RoutedEventArgs e)
    {
        Commit();
        var window = new SettingsWindow(this, _config.ExtraFields, ThreadUrl, ThemeService.Choice);
        if (window.ShowDialog() != true || window.Fields is not { } fields) return;
        _config.ThreadUrl = window.ThreadUrl;
        _config.Theme = window.Theme.ToString();

        // Entfernte Codes, die noch an Spielen hängen: nachfragen, damit nichts unsichtbar im Beitrag bleibt.
        var removed = _config.ExtraFields.Select(f => f.Code).Except(fields.Select(f => f.Code)).ToList();
        foreach (var code in removed)
        {
            var users = _doc.Platforms.SelectMany(p => p.Games).Where(g => g.HasExtra(code)).ToList();
            if (users.Count == 0) continue;
            var answer = MessageBox.Show(this,
                $"{code} ist bei {users.Count} Spiel(en) gesetzt.\n\nBei diesen Spielen ebenfalls entfernen?\n" +
                "(Nein: Der Code bleibt im Beitrag, ist aber in der App nicht mehr bedienbar.)",
                "Feld entfernen", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Yes)
                foreach (var g in users) g.SetExtra(code, false);
        }

        _config.ExtraFields = fields;
        var saved = true;
        try { _store.SaveConfig(_config); }
        catch (Exception ex)
        {
            saved = false;
            MessageBox.Show(this,
                "Konfiguration konnte nicht gespeichert werden: " + ex.Message +
                Environment.NewLine + Environment.NewLine + "Die Einstellungen gelten nur bis zum Beenden der App.",
                "Einstellungen", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        ThemeService.Apply(window.Theme);
        ReloadExtraColumns();
        StatusText.Text = saved
            ? $"Einstellungen gespeichert ({fields.Count} Zusatzfeld(er))."
            : "Einstellungen nur für diese Sitzung übernommen (Speichern fehlgeschlagen).";
    }

    // ---------- Dokument / Speichern ----------

    void LoadDocument(LogDocument doc)
    {
        _doc = doc;
        _doc.Attach();
        _doc.Changed += (_, _) => { _saveTimer.Stop(); _saveTimer.Start(); };
        PlatformList.ItemsSource = _doc.Platforms;
        OtherBox.DataContext = _doc;
        PlatformList.SelectedIndex = _doc.Platforms.Count > 0 ? 0 : -1;
    }

    /// <summary>Beendet eine laufende Zelleingabe, damit der Wert im Modell ankommt.</summary>
    void Commit()
    {
        GamesGrid.CommitEdit(DataGridEditingUnit.Row, true);
        GamesGrid.CommitEdit();
    }

    void Save()
    {
        _saveTimer.Stop();
        try
        {
            _store.Save(_doc);
            StatusText.Text = $"Gespeichert {DateTime.Now:T} – {_store.FilePath}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Speichern fehlgeschlagen: " + ex.Message;
        }
    }

    void OnClosing(object? sender, CancelEventArgs e)
    {
        Commit();
        Save();
    }

    // ---------- Plattformen ----------

    Platform? SelectedPlatform => PlatformList.SelectedItem as Platform;

    void OnPlatformChanged(object sender, SelectionChangedEventArgs e)
    {
        Commit();
        if (SelectedPlatform is not { } p)
        {
            GamesGrid.ItemsSource = null;
            return;
        }

        GamesGrid.ItemsSource = p.Games;
        UpdatePreview();
        if (CollectionViewSource.GetDefaultView(p.Games) is ListCollectionView view && view.SortDescriptions.Count == 0)
        {
            view.SortDescriptions.Add(new SortDescription(nameof(Game.Name), ListSortDirection.Ascending));
            view.IsLiveSorting = true;
            view.LiveSortingProperties.Add(nameof(Game.Name));
        }
    }

    void OnPlatformAdd(object sender, RoutedEventArgs e)
    {
        var name = TextInputWindow.Ask(this, "Neue Plattform", "Name der Plattform:")?.Trim();
        if (string.IsNullOrEmpty(name)) return;
        var p = new Platform { Name = name };
        _doc.Platforms.Add(p);
        PlatformList.SelectedItem = p;
    }

    void OnPlatformRename(object sender, RoutedEventArgs e)
    {
        if (SelectedPlatform is not { } p) return;
        var name = TextInputWindow.Ask(this, "Plattform umbenennen", "Neuer Name:", p.Name)?.Trim();
        if (string.IsNullOrEmpty(name)) return;
        p.Name = name;
        PlatformList.Items.Refresh();
    }

    void OnPlatformDelete(object sender, RoutedEventArgs e)
    {
        if (SelectedPlatform is not { } p) return;
        var answer = MessageBox.Show(this, $"„{p.Name}“ mit {p.Games.Count} Spiel(en) löschen?", "Plattform löschen",
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;
        var index = PlatformList.SelectedIndex;
        _doc.Platforms.Remove(p);
        PlatformList.SelectedIndex = Math.Min(index, _doc.Platforms.Count - 1);
    }

    void OnPlatformUp(object sender, RoutedEventArgs e) => MovePlatform(-1);
    void OnPlatformDown(object sender, RoutedEventArgs e) => MovePlatform(1);

    void MovePlatform(int delta)
    {
        if (SelectedPlatform is not { } p) return;
        var from = _doc.Platforms.IndexOf(p);
        var to = from + delta;
        if (to < 0 || to >= _doc.Platforms.Count) return;
        _doc.Platforms.Move(from, to);
        PlatformList.SelectedItem = p;
    }

    // ---------- Spiele ----------

    Game? _previewGame;

    /// <summary>Rendert Kommentar (und ggf. Details-Tabelle) des ausgewählten Spiels rechts neben dem Editor.</summary>
    void OnGameSelected(object sender, SelectionChangedEventArgs e) => UpdatePreview();

    void UpdatePreview()
    {
        var game = GamesGrid.SelectedItem as Game;
        if (!ReferenceEquals(game, _previewGame))
        {
            if (_previewGame != null) _previewGame.PropertyChanged -= OnPreviewGameChanged;
            _previewGame = game;
            if (_previewGame != null) _previewGame.PropertyChanged += OnPreviewGameChanged;
        }
        RenderPreview();
    }

    void OnPreviewGameChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Game.Comment)) RenderPreview();
    }

    void RenderPreview() =>
        CommentPreview.Markdown = _previewGame is { } g ? ForumMarkdown.ForPreview(g.Comment) : "";

    void OnNewGameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        AddGame();
        e.Handled = true;
    }

    void OnGameAdd(object sender, RoutedEventArgs e) => AddGame();

    void AddGame()
    {
        if (SelectedPlatform is not { } p) return;
        var name = NewGameBox.Text.Trim();
        if (name.Length == 0) return;
        var game = new Game { Name = name };
        p.Games.Add(game);
        NewGameBox.Clear();
        GamesGrid.SelectedItem = game;
        GamesGrid.ScrollIntoView(game);
        NewGameBox.Focus();
    }

    void OnGameDelete(object sender, RoutedEventArgs e)
    {
        if (SelectedPlatform is not { } p || (sender as FrameworkElement)?.DataContext is not Game g) return;
        var answer = MessageBox.Show(this, $"„{g.Name}“ löschen?", "Spiel löschen", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;
        Commit();
        p.Games.Remove(g);
    }

    /// <summary>Der Link wird nur im Dialog gesetzt; die Tabelle zeigt nur, ob einer vorhanden ist.</summary>
    void OnLinkEdit(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Game g) return;
        Commit();
        if (LinkWindow.Ask(this, g.Name, g.Link) is not { } link) return;
        g.Link = link;
        StatusText.Text = link.Length == 0 ? $"Link von „{g.Name}“ entfernt." : "Link gesetzt: " + g.Link;
    }

    /// <summary>„Fertig“/„Abgebrochen“ setzt automatisch auch „Gespielt“ (so wie im Beitrag üblich).</summary>
    void OnFinishFlagClick(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { IsChecked: true, DataContext: Game g }) g.Played = true;
    }

    /// <summary>Ein Klick auf Text-Zellen startet direkt die Bearbeitung.</summary>
    void OnCellMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGridCell { IsEditing: false, IsReadOnly: false } cell) return;
        var editable = cell.Column is DataGridTextColumn or DataGridTemplateColumn { CellEditingTemplate: not null };
        if (!editable) return;
        if (!cell.IsFocused) cell.Focus();
        GamesGrid.BeginEdit(e);
    }

    // ---------- Monatsablauf ----------

    void OnNewMonth(object sender, RoutedEventArgs e)
    {
        Commit();
        var answer = MessageBox.Show(this,
            "Aktuellen Stand archivieren, alle ▶-Markierungen zurücksetzen und alle nicht gesperrten (🔒) Kommentare leeren?\n\n" +
            "„Fertig“, „Abgebrochen“ und gesperrte Kommentare bleiben erhalten.",
            "Neuer Monat", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        if (!TryArchive("neuer-monat", "Neuer Monat")) return;
        _doc.StartNewMonth();
        Save();
        StatusText.Text = "Neuer Monat begonnen (Stand archiviert).";
    }

    bool TryArchive(string label, string caption)
    {
        try
        {
            _store.Archive(_doc, DateTime.Now, label);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Archivieren fehlgeschlagen: " + ex.Message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    void OnNewYear(object sender, RoutedEventArgs e)
    {
        Commit();
        var total = _doc.Platforms.Sum(p => p.Games.Count);
        var kept = _doc.Platforms.Sum(p => p.Games.Count(g => !g.Completed && !g.Aborted));
        var answer = MessageBox.Show(this,
            $"Neues Jahr beginnen?\n\n{kept} von {total} Spiele werden übernommen (alle, die nicht abgeschlossen oder abgebrochen sind). " +
            "Alles andere sowie „Außerdem“ fällt weg, Plattformen bleiben. Nicht gesperrte (🔒) Kommentare werden geleert.\n\n" +
            "Der aktuelle Stand wird vorher archiviert.",
            "Neues Jahr", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        if (!TryArchive("jahreswechsel", "Neues Jahr")) return;
        LoadDocument(_doc.CreateNextYear());
        Save();
        StatusText.Text = $"Neues Jahr begonnen: {kept} Spiele übernommen (alter Stand archiviert).";
    }

    void OnArchive(object sender, RoutedEventArgs e)
    {
        Commit();
        var window = new ArchiveWindow(this, _store, _config.ExtraFields);
        if (window.ShowDialog() != true || window.Restored is not { } restored) return;

        if (!TryArchive("vor-wiederherstellung", "Wiederherstellen")) return;
        LoadDocument(restored);
        Save();
        StatusText.Text = "Archivierter Stand wiederhergestellt (vorheriger Stand archiviert).";
    }

    void OnImport(object sender, RoutedEventArgs e)
    {
        Commit();
        var text = TextInputWindow.Ask(this, "Beitrag importieren",
            "Forum-Markdown des Monatsbeitrags einfügen (ersetzt den aktuellen Stand, der vorher archiviert wird):",
            multiline: true);
        if (string.IsNullOrWhiteSpace(text)) return;

        var parsed = ForumPostParser.Parse(text);
        if (parsed.Platforms.Count == 0)
        {
            MessageBox.Show(this, "Keine Plattformen (## Überschriften) gefunden.", "Import", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryArchive("vor-import", "Import")) return;
        LoadDocument(parsed);
        Save();
        StatusText.Text = $"Importiert: {parsed.Platforms.Count} Plattformen, {parsed.Platforms.Sum(p => p.Games.Count)} Spiele.";
    }

    // ---------- Beitrag ----------

    void OnTabChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, Tabs)) return;
        Commit();
        if (ReferenceEquals(Tabs.SelectedItem, PostTab)) PostBox.Text = ForumPostWriter.Write(_doc, _config.ExtraFields);
    }

    void OnCopyPost(object sender, RoutedEventArgs e)
    {
        Commit();
        var text = ForumPostWriter.Write(_doc, _config.ExtraFields);
        PostBox.Text = text;
        try
        {
            Clipboard.SetText(text);
            StatusText.Text = "Beitrag in die Zwischenablage kopiert.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Kopieren fehlgeschlagen: " + ex.Message;
        }
    }
}
