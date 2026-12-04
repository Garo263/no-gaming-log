using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace NoGamingLog.App;

public sealed class AboutWindow : Window
{
    public AboutWindow(Window owner, string dataDirectory, string threadUrl)
    {
        Owner = owner;
        Title = "Über " + AppInfo.Name;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var panel = new StackPanel { Margin = new Thickness(18) };

        panel.Children.Add(new Image
        {
            Source = AppInfo.LargeIcon,
            Width = 128,
            Height = 128,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8),
        });
        panel.Children.Add(new TextBlock
        {
            Text = AppInfo.Name,
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        var version = new TextBlock
        {
            Text = $"Version {AppInfo.Version} · {RuntimeInformation.FrameworkDescription}",
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 12),
        };
        version.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        panel.Children.Add(version);

        panel.Children.Add(Paragraph(
            "Hilft beim Pflegen des jährlich fortlaufenden Gaming-Logs im Forum von Nintendo-Online.de und erzeugt " +
            "den Forum-Markdown für den Monatsbeitrag."));

        panel.Children.Add(Paragraph(
            "Inoffizielles Fan-Projekt: Es ist weder Teil von Nintendo-Online.de noch mit der Seite, deren Team oder " +
            "Nintendo verbunden oder von ihnen unterstützt. Alle Namen und Marken gehören ihren jeweiligen Inhabern.",
            italic: true));

        panel.Children.Add(Row("Autor", Link($"@{AppInfo.GitHubUser} auf GitHub", $"https://github.com/{AppInfo.GitHubUser}")));
        panel.Children.Add(Row("Quellcode", Link(AppInfo.RepoUrl, AppInfo.RepoUrl)));
        panel.Children.Add(Row("Lizenz", Link("MIT-Lizenz", AppInfo.RepoUrl + "/blob/main/LICENSE")));
        panel.Children.Add(Row("Thread", Link(threadUrl, threadUrl)));

        var folder = new TextBlock();
        var open = new Hyperlink(new Run(dataDirectory));
        open.Click += (_, _) => Try(() => AppInfo.OpenFolder(dataDirectory));
        folder.Inlines.Add(open);
        folder.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(Row("Daten", folder));

        panel.Children.Add(Row("Enthält", new TextBlock
        {
            Text = "Markdig (BSD-2-Clause, Alexandre Mutel) · Markdig.Wpf (MIT, Nicolas Musset)",
            TextWrapping = TextWrapping.Wrap,
        }));

        var close = new Button { Content = "Schließen", Width = 90, IsDefault = true, IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        panel.Children.Add(close);

        Content = panel;
    }

    static TextBlock Paragraph(string text, bool italic = false) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 0, 0, 10),
        FontStyle = italic ? FontStyles.Italic : FontStyles.Normal,
    };

    static UIElement Row(string label, UIElement value)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var l = new TextBlock { Text = label };
        l.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        Grid.SetColumn(value, 1);
        grid.Children.Add(l);
        grid.Children.Add(value);
        return grid;
    }

    TextBlock Link(string text, string url)
    {
        var link = new Hyperlink(new Run(text));
        link.Click += (_, _) => Try(() => AppInfo.OpenUrl(url));
        var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
        block.Inlines.Add(link);
        return block;
    }

    void Try(Action action)
    {
        try { action(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}
