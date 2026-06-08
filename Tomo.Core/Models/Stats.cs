namespace Tomo.Models;

/// <summary>
/// Daily/cycle counters. Mirrors the source app's <c>Stats</c> interface (src/types.ts).
/// The daily count rolls over at local midnight; the cycle count tracks progress
/// toward the next long break and is preserved across a day rollover.
/// </summary>
public sealed class Stats
{
    /// <summary>ISO date (yyyy-MM-dd, local) the daily count belongs to.</summary>
    public string Date { get; set; } = "";

    /// <summary>Pomodoros completed today.</summary>
    public int TodayCount { get; set; }

    /// <summary>Pomodoros completed in the current long-break cycle (0..LongEvery).</summary>
    public int CycleCount { get; set; }
}
