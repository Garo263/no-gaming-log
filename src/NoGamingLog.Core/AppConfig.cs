using System.Text.RegularExpressions;

namespace NoGamingLog.Core;

/// <summary>Zusätzliches Status-Feld: Label für die Oberfläche, Code für den Beitrag (z. B. :trophy:).</summary>
public sealed partial class ExtraField
{
    public string Label { get; set; } = "";
    public string Code { get; set; } = "";

    [GeneratedRegex(@"^:[a-z0-9_+\-]+:$")]
    private static partial Regex Valid();

    static readonly string[] Reserved = [ForumPostWriter.Play, ForumPostWriter.Done, ForumPostWriter.Stop];

    /// <summary>Bringt „trophy“, „:Trophy:“ usw. in die Form „:trophy:“. Gibt null zurück, wenn das kein gültiger Code ist.</summary>
    public static string? NormalizeCode(string? input)
    {
        var s = (input ?? "").Trim().Trim(':').ToLowerInvariant();
        var code = $":{s}:";
        return Valid().IsMatch(code) ? code : null;
    }

    /// <summary>Die drei fest eingebauten Status-Kürzel sind als Zusatzfeld nicht erlaubt.</summary>
    public static bool IsReserved(string code) => Reserved.Contains(code);
}

public sealed class AppConfig
{
    public const string DefaultThreadUrl = "https://forum.nintendo-online.de/t/gaming-log-2026/453112";

    /// <summary>Link zum Gaming-Log-Thread im Forum (leer = Standard).</summary>
    public string ThreadUrl { get; set; } = DefaultThreadUrl;

    public List<ExtraField> ExtraFields { get; set; } = [];

    /// <summary>Darstellung: "System" (Windows-Einstellung), "Light" oder "Dark".</summary>
    public string Theme { get; set; } = "System";
}
