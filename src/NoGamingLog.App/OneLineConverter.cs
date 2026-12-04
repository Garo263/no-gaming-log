using System.Globalization;
using System.Windows.Data;

namespace NoGamingLog.App;

/// <summary>Macht aus einem mehrzeiligen Kommentar eine Zeile für die Tabelle (Zeilenumbrüche werden zu „ ⏎ “).</summary>
public sealed class OneLineConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = value as string ?? "";
        var lines = text.Replace("\r\n", "\n").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ⏎ ", lines);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
