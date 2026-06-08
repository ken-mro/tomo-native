namespace Tomo.Models;

/// <summary>
/// User-configurable settings. Mirrors the source app's <c>Settings</c> interface
/// (src/types.ts) minus <c>pipLayout</c> (Picture-in-Picture is deferred).
/// Persisted as JSON under the "tomo.settings" preference key.
/// </summary>
public sealed class Settings
{
    /// <summary>Work interval length, in minutes.</summary>
    public int WorkMin { get; set; } = 25;
    public int ShortMin { get; set; } = 5;
    public int LongMin { get; set; } = 15;

    /// <summary>Completed work sessions before a long break.</summary>
    public int LongEvery { get; set; } = 4;

    public bool AutoStartBreaks { get; set; }
    public bool AutoStartPomodoros { get; set; }

    /// <summary>Playback volume, 0..1.</summary>
    public double Volume { get; set; } = 0.7;

    public bool TickingEnabled { get; set; }

    /// <summary>Built-in sound id ("bell"/"digital"/"chime"/"gentle") or "custom".</summary>
    public string Sound { get; set; } = "bell";

    /// <summary>Keep the alarm audible with the screen off (background audio + notification).</summary>
    public bool BackgroundAlarm { get; set; } = true;

    public Settings Clone() => (Settings)MemberwiseClone();
}
