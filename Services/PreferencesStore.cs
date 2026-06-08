using System.Text.Json;
using Tomo.Models;
using Tomo.Services;

namespace Tomo.Services;

/// <summary>
/// Local persistence on MAUI <see cref="Preferences"/> + JSON (replaces localStorage;
/// see src/lib/storage.ts). All writes are best-effort (non-fatal on failure), as in
/// the source.
/// </summary>
public sealed class PreferencesStore : IPreferencesStore
{
    private const string SettingsKey = "tomo.settings";
    private const string StatsKey = "tomo.stats";
    private const string ThemeKey = "tomo.theme";
    private const string LangKey = "tomo.lang";

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public Settings LoadSettings()
    {
        try
        {
            var raw = Preferences.Get(SettingsKey, null);
            if (string.IsNullOrEmpty(raw)) return new Settings();
            // Deserialize over defaults so any missing/new field keeps a sane value.
            var loaded = JsonSerializer.Deserialize<Settings>(raw, Json);
            return loaded ?? new Settings();
        }
        catch
        {
            return new Settings();
        }
    }

    public void SaveSettings(Settings settings)
    {
        try { Preferences.Set(SettingsKey, JsonSerializer.Serialize(settings, Json)); }
        catch { /* non-fatal */ }
    }

    public Stats LoadStats(string today)
    {
        try
        {
            var raw = Preferences.Get(StatsKey, null);
            if (!string.IsNullOrEmpty(raw))
            {
                var s = JsonSerializer.Deserialize<Stats>(raw, Json);
                if (s is not null)
                {
                    // Daily rollover: reset today's count but keep cycle progress.
                    if (s.Date != today)
                        return new Stats { Date = today, TodayCount = 0, CycleCount = s.CycleCount };
                    return s;
                }
            }
        }
        catch { /* fall through to fresh */ }
        return new Stats { Date = today, TodayCount = 0, CycleCount = 0 };
    }

    public void SaveStats(Stats stats)
    {
        try { Preferences.Set(StatsKey, JsonSerializer.Serialize(stats, Json)); }
        catch { /* non-fatal */ }
    }

    public string? LoadTheme() => Preferences.Get(ThemeKey, null);
    public void SaveTheme(string theme) => Preferences.Set(ThemeKey, theme);

    public string? LoadLanguage() => Preferences.Get(LangKey, null);
    public void SaveLanguage(string code) => Preferences.Set(LangKey, code);
}
