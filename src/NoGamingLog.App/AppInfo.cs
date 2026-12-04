using System.Diagnostics;
using System.Reflection;

namespace NoGamingLog.App;

public static class AppInfo
{
    public const string Name = "Nintendo-Online Gaming-Log";
    public const string GitHubUser = "Garo263";
    public const string RepoUrl = "https://github.com/Garo263/no-gaming-log";

    public static string Version
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            return v?.Split('+')[0] ?? "?";
        }
    }

    /// <summary>Öffnet eine http(s)-Adresse im Standardbrowser. Andere Schemata werden abgelehnt.</summary>
    public static void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            throw new ArgumentException("Nur http(s)-Links werden geöffnet.", nameof(url));
        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    /// <summary>Öffnet einen Ordner im Explorer (wird bei Bedarf angelegt).</summary>
    public static void OpenFolder(string path)
    {
        System.IO.Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
