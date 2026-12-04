using System.Configuration;
using System.Data;
using System.Windows;
using NoGamingLog.Core;

namespace NoGamingLog.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Alle Fenster (auch die im Code gebauten Dialoge) bekommen das Anwendungssymbol.
        string? theme = null;
        try { theme = new LogStore(LogStore.ResolveDataDirectory()).LoadConfig().Theme; }
        catch { /* Konfiguration unlesbar: Windows-Einstellung verwenden */ }
        ThemeService.Initialize(theme);

        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((s, _) => { if (s is Window { Icon: null } w) w.Icon = AppInfo.WindowIcon; }));
        base.OnStartup(e);
    }
}

