using System.Windows;
using System.Windows.Controls;
using NoGamingLog.Core;

namespace NoGamingLog.App;

/// <summary>Dialog zum Setzen des Links eines Spiels: einfügen, prüfen, öffnen, entfernen.</summary>
public sealed class LinkWindow : Window
{
    readonly TextBox _box = new();
    readonly Button _open = new() { Content = "🌐 Öffnen", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 0, 6, 0) };
    readonly TextBlock _result = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };

    LinkWindow(string gameName, string current)
    {
        Title = "Link – " + gameName;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        _box.Text = current;
        _result.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");

        var paste = new Button { Content = "📋 Aus Zwischenablage einfügen", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 0, 6, 0) };
        var clear = new Button { Content = "Entfernen", Padding = new Thickness(10, 3, 10, 3) };
        var ok = new Button { Content = "OK", Width = 80, Margin = new Thickness(0, 0, 6, 0), IsDefault = true };
        var cancel = new Button { Content = "Abbrechen", Width = 80, IsCancel = true };

        paste.Click += (_, _) =>
        {
            try
            {
                var text = Clipboard.GetText();
                if (string.IsNullOrWhiteSpace(text)) { _result.Text = "Die Zwischenablage enthält keinen Text."; return; }
                _box.Text = text.Trim();
            }
            catch (Exception ex) { _result.Text = "Zwischenablage nicht lesbar: " + ex.Message; }
        };
        _open.Click += (_, _) =>
        {
            try { AppInfo.OpenUrl(ForumUrlCleaner.Clean(_box.Text)); }
            catch (Exception ex) { _result.Text = "Link konnte nicht geöffnet werden: " + ex.Message; }
        };
        clear.Click += (_, _) => _box.Clear();
        ok.Click += (_, _) => DialogResult = true;
        _box.TextChanged += (_, _) => ShowResult();

        var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        tools.Children.Add(paste);
        tools.Children.Add(_open);
        tools.Children.Add(clear);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock { Text = "Link (Forum-Links werden automatisch gekürzt):", Margin = new Thickness(0, 0, 0, 6) });
        root.Children.Add(_box);
        root.Children.Add(_result);
        root.Children.Add(tools);
        root.Children.Add(buttons);
        Content = root;

        ShowResult();
        Loaded += (_, _) => { _box.Focus(); _box.SelectAll(); };
    }

    void ShowResult()
    {
        var cleaned = ForumUrlCleaner.Clean(_box.Text);
        _open.IsEnabled = Uri.TryCreate(cleaned, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
        _result.Text = cleaned.Length == 0 ? "Kein Link gesetzt." : cleaned == _box.Text.Trim() ? "Wird so gespeichert." : "Wird gespeichert als: " + cleaned;
    }

    /// <summary>Gibt den neuen (bereits gekürzten) Link zurück, leer zum Entfernen, oder null bei Abbruch.</summary>
    public static string? Ask(Window owner, string gameName, string current)
    {
        var window = new LinkWindow(gameName, current) { Owner = owner };
        return window.ShowDialog() == true ? ForumUrlCleaner.Clean(window._box.Text) : null;
    }
}
