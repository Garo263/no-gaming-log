using System.Globalization;
using System.Windows.Data;

namespace NoGamingLog.App;

/// <summary>Wert: Game.Extras (Liste von Codes), Parameter: Code. Ergebnis: ist der Code gesetzt?</summary>
public sealed class ExtraFlagConverter : IValueConverter
{
    public static readonly ExtraFlagConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is List<string> extras && parameter is string code && extras.Contains(code);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
