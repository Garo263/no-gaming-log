using System.Windows;
using System.Windows.Controls;

namespace NoGamingLog.App;

/// <summary>Einfacher Eingabedialog (einzeilig oder mehrzeilig), komplett im Code gebaut.</summary>
public sealed class TextInputWindow : Window
{
    readonly TextBox _box = new();

    TextInputWindow(string title, string prompt, string initial, bool multiline)
    {
        Title = title;
        Width = multiline ? 700 : 420;
        Height = multiline ? 520 : 170;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        _box.Text = initial;
        if (multiline)
        {
            _box.AcceptsReturn = true;
            _box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _box.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            _box.FontFamily = new System.Windows.Media.FontFamily("Consolas");
        }

        var ok = new Button { Content = "OK", Width = 80, Margin = new Thickness(0, 0, 6, 0), IsDefault = !multiline };
        var cancel = new Button { Content = "Abbrechen", Width = 80, IsCancel = true };
        ok.Click += (_, _) => DialogResult = true;

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var root = new DockPanel { Margin = new Thickness(10) };
        var label = new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 6) };
        DockPanel.SetDock(label, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(label);
        root.Children.Add(buttons);
        root.Children.Add(_box);
        Content = root;

        Loaded += (_, _) => { _box.Focus(); _box.SelectAll(); };
    }

    /// <summary>Gibt den eingegebenen Text zurück oder null bei Abbruch.</summary>
    public static string? Ask(Window owner, string title, string prompt, string initial = "", bool multiline = false)
    {
        var w = new TextInputWindow(title, prompt, initial, multiline) { Owner = owner };
        return w.ShowDialog() == true ? w._box.Text : null;
    }
}
