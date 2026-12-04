using System.Windows;
using System.Windows.Controls;
using Markdig.Wpf;
using NoGamingLog.Core;

namespace NoGamingLog.App;

/// <summary>Zeigt archivierte Stände als Beitrag (Markdown und Ansicht) und kann einen davon wiederherstellen.</summary>
public sealed class ArchiveWindow : Window
{
    readonly ListBox _list = new();
    readonly TextBox _source = new() { IsReadOnly = true, FontFamily = new System.Windows.Media.FontFamily("Consolas"), TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly MarkdownViewer _viewer = new();
    readonly Button _copy = new() { Content = "Beitrag kopieren", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 6, 6), IsEnabled = false };
    readonly Button _restore = new() { Content = "Als aktuellen Stand wiederherstellen", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 6, 6), IsEnabled = false };
    readonly IReadOnlyList<ExtraField> _extraFields;
    LogDocument? _selected;

    /// <summary>Der vom Benutzer zur Wiederherstellung gewählte Stand, sonst null.</summary>
    public LogDocument? Restored { get; private set; }

    public ArchiveWindow(Window owner, LogStore store, IReadOnlyList<ExtraField> extraFields)
    {
        _extraFields = extraFields;
        Owner = owner;
        Title = "Archiv";
        Width = 1000;
        Height = 650;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var archives = store.ListArchives();
        _list.ItemsSource = archives;

        _viewer.SetResourceReference(Control.BackgroundProperty, "ViewerBackgroundBrush");
        _viewer.SetResourceReference(Control.ForegroundProperty, "ViewerForegroundBrush");

        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "Ansicht", Content = new Border { Child = _viewer } });
        tabs.Items.Add(new TabItem { Header = "Markdown", Content = _source });

        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        buttons.Children.Add(_copy);
        buttons.Children.Add(_restore);

        var right = new DockPanel();
        DockPanel.SetDock(buttons, Dock.Top);
        right.Children.Add(buttons);
        right.Children.Add(tabs);

        var grid = new Grid { Margin = new Thickness(8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(_list, 0);
        Grid.SetColumn(right, 2);
        grid.Children.Add(_list);
        grid.Children.Add(right);
        Content = grid;

        if (archives.Count == 0) _source.Text = "Noch keine archivierten Stände vorhanden.";

        _list.SelectionChanged += (_, _) => Show(_list.SelectedItem as ArchiveInfo);
        _copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(_source.Text); }
            catch (Exception ex) { MessageBox.Show(this, "Kopieren fehlgeschlagen: " + ex.Message); }
        };
        _restore.Click += (_, _) =>
        {
            if (_selected is null || _list.SelectedItem is not ArchiveInfo info) return;
            var answer = MessageBox.Show(this,
                $"Stand vom {info} wiederherstellen?\n\nDer aktuelle Stand wird vorher archiviert.",
                "Wiederherstellen", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return;
            Restored = _selected;
            DialogResult = true;
        };

        if (archives.Count > 0) _list.SelectedIndex = 0;
    }

    void Show(ArchiveInfo? info)
    {
        _selected = null;
        _copy.IsEnabled = _restore.IsEnabled = false;
        if (info is null) return;

        try
        {
            _selected = LogStore.LoadFile(info.Path);
            _source.Text = ForumPostWriter.Write(_selected, _extraFields);
            _viewer.Markdown = ForumMarkdown.ForPreview(_source.Text);
            _copy.IsEnabled = _restore.IsEnabled = true;
        }
        catch (Exception ex)
        {
            _source.Text = "Archiv konnte nicht gelesen werden: " + ex.Message;
            _viewer.Markdown = "";
        }
    }
}
