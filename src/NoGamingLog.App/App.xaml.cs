using System.Configuration;
using System.Data;
using System.Windows;

namespace NoGamingLog.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Alle Fenster (auch die im Code gebauten Dialoge) bekommen das Anwendungssymbol.
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((s, _) => { if (s is Window { Icon: null } w) w.Icon = AppInfo.WindowIcon; }));
        base.OnStartup(e);
    }
}

