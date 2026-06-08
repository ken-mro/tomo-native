using Tomo.Models;

namespace Tomo.Services;

/// <summary>
/// Local persistence (replaces the web app's localStorage; see src/lib/storage.ts).
/// Keys: "tomo.settings", "tomo.stats", "tomo.theme", "tomo.lang".
/// </summary>
public interface IPreferencesStore
{
    Settings LoadSettings();
    void SaveSettings(Settings settings);

    /// <summary>
    /// Loads stats applying the daily rollover: if the stored date is not today,
    /// reset <see cref="Stats.TodayCount"/> to 0 but preserve
    /// <see cref="Stats.CycleCount"/> (port of loadStats(), storage.ts).
    /// </summary>
    Stats LoadStats(string today);
    void SaveStats(Stats stats);

    string? LoadTheme();        // "light" | "dark" | null
    void SaveTheme(string theme);

    string? LoadLanguage();     // "en" | "ja" | "zh" | "es" | null
    void SaveLanguage(string code);
}
