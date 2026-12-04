using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using NoGamingLog.Core;

namespace NoGamingLog.App;

/// <summary>Einstellungen: Thread-Link und Zusatzfelder (Label für die App, Code für den Beitrag, z. B. :trophy:).</summary>
public sealed class SettingsWindow : Window
{
    readonly ObservableCollection<ExtraField> _rows;
    readonly TextBox _threadBox = new();
    readonly DataGrid _grid = new()
    {
        AutoGenerateColumns = false,
        CanUserAddRows = false,
        CanUserDeleteRows = false,
        HeadersVisibility = DataGridHeadersVisibility.Column,
        SelectionMode = DataGridSelectionMode.Single,
    };

    /// <summary>Die geprüften Zusatzfelder nach OK, sonst null.</summary>
    public List<ExtraField>? Fields { get; private set; }

    /// <summary>Die geprüfte Thread-URL (ohne Query/Fragment) nach OK.</summary>
    public string ThreadUrl { get; private set; } = AppConfig.DefaultThreadUrl;

    readonly ComboBox _themeBox = new() { Width = 220, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>Die gewählte Darstellung nach OK.</summary>
    public ThemeChoice Theme => _themeBox.SelectedIndex switch { 1 => ThemeChoice.Light, 2 => ThemeChoice.Dark, _ => ThemeChoice.System };

    public SettingsWindow(Window owner, IEnumerable<ExtraField> current, string threadUrl, ThemeChoice theme)
    {
        _themeBox.Items.Add("Windows-Einstellung");
        _themeBox.Items.Add("Hell");
        _themeBox.Items.Add("Dunkel");
        _themeBox.SelectedIndex = theme switch { ThemeChoice.Light => 1, ThemeChoice.Dark => 2, _ => 0 };

        Owner = owner;
        Title = "Einstellungen";
        Width = 600;
        Height = 590;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        _threadBox.Text = string.IsNullOrWhiteSpace(threadUrl) ? AppConfig.DefaultThreadUrl : threadUrl;

        _rows = new ObservableCollection<ExtraField>(current.Select(f => new ExtraField { Label = f.Label, Code = f.Code }));
        _grid.ItemsSource = _rows;
        _grid.Columns.Add(new DataGridTextColumn { Header = "Label (Spalte in der App)", Binding = new System.Windows.Data.Binding(nameof(ExtraField.Label)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn { Header = "Code im Beitrag (z. B. :trophy:)", Binding = new System.Windows.Data.Binding(nameof(ExtraField.Code)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });

        var threadPanel = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var threadLabel = new TextBlock { Text = "Thread-Link (Button „🌐 Thread“):", Margin = new Thickness(0, 0, 0, 4) };
        DockPanel.SetDock(threadLabel, Dock.Top);
        threadPanel.Children.Add(threadLabel);
        threadPanel.Children.Add(_threadBox);

        var themePanel = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var themeLabel = new TextBlock { Text = "Darstellung:", Margin = new Thickness(0, 0, 0, 4) };
        DockPanel.SetDock(themeLabel, Dock.Top);
        themePanel.Children.Add(themeLabel);
        themePanel.Children.Add(_themeBox);

        var hint = new TextBlock
        {
            Text = "Zusatzfelder: Jedes Feld wird eine Spalte pro Spiel. Ist das Häkchen gesetzt, steht der Code vor dem Titel " +
                   "(wie :play_button:). Im Archiv werden diese Codes nicht in Symbole aufgelöst.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8),
        };

        var add = new Button { Content = "＋ Neu", Padding = new Thickness(10, 2, 10, 2), Margin = new Thickness(0, 0, 6, 0) };
        var remove = new Button { Content = "Entfernen", Padding = new Thickness(10, 2, 10, 2), Margin = new Thickness(0, 0, 6, 0) };
        var up = new Button { Content = "▲", Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 6, 0) };
        var down = new Button { Content = "▼", Padding = new Thickness(8, 2, 8, 2) };
        var ok = new Button { Content = "OK", Width = 80, Margin = new Thickness(0, 0, 6, 0), IsDefault = true };
        var cancel = new Button { Content = "Abbrechen", Width = 80, IsCancel = true };

        add.Click += (_, _) =>
        {
            _grid.CommitEdit(DataGridEditingUnit.Row, true);
            var row = new ExtraField();
            _rows.Add(row);
            _grid.SelectedItem = row;
            _grid.CurrentCell = new DataGridCellInfo(row, _grid.Columns[0]);
            _grid.BeginEdit();
        };
        remove.Click += (_, _) =>
        {
            _grid.CommitEdit(DataGridEditingUnit.Row, true);
            if (_grid.SelectedItem is ExtraField f) _rows.Remove(f);
        };
        up.Click += (_, _) => Move(-1);
        down.Click += (_, _) => Move(1);
        ok.Click += (_, _) =>
        {
            _grid.CommitEdit(DataGridEditingUnit.Row, true);
            if (ValidateThread() is not { } url) return;
            if (ValidateFields() is not { } fields) return;
            ThreadUrl = url;
            Fields = fields;
            DialogResult = true;
        };

        var left = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var b in new[] { add, remove, up, down }) left.Children.Add(b);
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(ok);
        right.Children.Add(cancel);
        var bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(right, Dock.Right);
        bottom.Children.Add(right);
        bottom.Children.Add(left);

        var root = new DockPanel { Margin = new Thickness(10) };
        DockPanel.SetDock(themePanel, Dock.Top);
        DockPanel.SetDock(threadPanel, Dock.Top);
        DockPanel.SetDock(hint, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        root.Children.Add(themePanel);
        root.Children.Add(threadPanel);
        root.Children.Add(hint);
        root.Children.Add(bottom);
        root.Children.Add(_grid);
        Content = root;
    }

    void Move(int delta)
    {
        _grid.CommitEdit(DataGridEditingUnit.Row, true);
        if (_grid.SelectedItem is not ExtraField f) return;
        var from = _rows.IndexOf(f);
        var to = from + delta;
        if (to < 0 || to >= _rows.Count) return;
        _rows.Move(from, to);
        _grid.SelectedItem = f;
    }

    /// <summary>Leer = Standard; sonst muss es eine http(s)-Adresse sein. Query und Fragment (?u=…) werden entfernt.</summary>
    string? ValidateThread()
    {
        var text = _threadBox.Text.Trim();
        if (text.Length == 0) return AppConfig.DefaultThreadUrl;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            Warn("Der Thread-Link muss eine http(s)-Adresse sein.");
            return null;
        }
        return uri.GetLeftPart(UriPartial.Path);
    }

    /// <summary>Normalisiert Codes, prüft Label, Duplikate und die fest eingebauten Kürzel.</summary>
    List<ExtraField>? ValidateFields()
    {
        var result = new List<ExtraField>();
        foreach (var row in _rows)
        {
            var label = (row.Label ?? "").Trim();
            if (label.Length == 0 && string.IsNullOrWhiteSpace(row.Code)) continue; // leere Zeile ignorieren

            if (label.Length == 0) return Fail("Jedes Zusatzfeld braucht ein Label.");
            var code = ExtraField.NormalizeCode(row.Code);
            if (code is null) return Fail($"„{row.Code}“ ist kein gültiger Code. Erlaubt sind Kleinbuchstaben, Ziffern, _, + und -, z. B. :trophy:.");
            if (ExtraField.IsReserved(code)) return Fail($"{code} ist schon fest eingebaut (▶ / 🏁 / 🛑).");
            if (result.Any(r => r.Code == code)) return Fail($"Der Code {code} kommt doppelt vor.");
            result.Add(new ExtraField { Label = label, Code = code });
        }
        return result;
    }

    List<ExtraField>? Fail(string message)
    {
        Warn(message);
        return null;
    }

    void Warn(string message) =>
        MessageBox.Show(this, message, "Einstellungen", MessageBoxButton.OK, MessageBoxImage.Warning);
}
