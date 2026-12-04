using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace NoGamingLog.App;

public enum ThemeChoice { System, Light, Dark }

/// <summary>
/// Hell/Dunkel: Das Fluent-Theme von WPF liefert die Steuerelemente (folgt auf Wunsch der Windows-Einstellung),
/// dazu kommen die Markenfarben (Grün, Gold, Creme) als dynamische Ressourcen für die eigenen Flächen.
/// </summary>
public static class ThemeService
{
    public static ThemeChoice Choice { get; private set; } = ThemeChoice.System;
    public static bool IsDark { get; private set; }

    public static ThemeChoice Parse(string? setting) =>
        Enum.TryParse<ThemeChoice>(setting, ignoreCase: true, out var c) ? c : ThemeChoice.System;

    public static void Initialize(string? setting)
    {
        // Wechselt Windows zwischen Hell und Dunkel, folgt die App mit (nur im Modus „System“).
        // Das statische Ereignis wird beim Beenden abgemeldet, damit es die App nicht überlebt.
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        Application.Current.Exit += (_, _) => SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        Apply(Parse(setting));
    }

    static void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General) return;
        // Das Ereignis kommt nicht vom UI-Thread: Zustand und Registry erst dort lesen.
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (Choice == ThemeChoice.System) Apply(Choice);
        });
    }

    public static void Apply(ThemeChoice choice)
    {
        Choice = choice;
        var app = Application.Current;
        app.ThemeMode = choice switch
        {
            ThemeChoice.Light => ThemeMode.Light,
            ThemeChoice.Dark => ThemeMode.Dark,
            _ => ThemeMode.System,
        };
        IsDark = choice == ThemeChoice.Dark || (choice == ThemeChoice.System && WindowsUsesDarkMode());
        SetPalette(app.Resources, IsDark);
    }

    static bool WindowsUsesDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
        }
        catch { return false; }
    }

    // Marke: tiefes Grün, Gold, Creme (angelehnt an die Farbwelt von Nintendo-Online.de, ohne dessen Logo).
    static void SetPalette(ResourceDictionary r, bool dark)
    {
        Set(r, "HeaderBackgroundBrush", dark ? "#173126" : "#254C3B");
        Set(r, "HeaderForegroundBrush", "#F2EFE4");
        Set(r, "HeaderHoverBrush", "#26FFFFFF");
        Set(r, "HeaderPressedBrush", "#40FFFFFF");
        Set(r, "HeaderFocusBrush", "#1AFFFFFF");
        Set(r, "MutedBrush", dark ? "#A9B0A4" : "#5E635A");
        Set(r, "LineBrush", dark ? "#3A4A41" : "#D9D4C3");
        Set(r, "AccentBrush", dark ? "#BBA764" : "#254C3B");
        Set(r, "ViewerBackgroundBrush", dark ? "#202020" : "#FFFFFF");
        Set(r, "ViewerForegroundBrush", dark ? "#F2EFE4" : "#20211C");
    }

    static void Set(ResourceDictionary r, string key, string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        r[key] = brush;
    }
}
