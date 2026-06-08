using Tomo.Models;

namespace Tomo.Services;

/// <summary>
/// The Pomodoro state machine. Framework-agnostic port of src/hooks/useTimer.ts so
/// it can be unit-tested without any UI. The countdown is drift-free: remaining time
/// is always derived from an absolute end timestamp, never accumulated.
/// </summary>
public interface ITimerEngine
{
    Mode Mode { get; }
    bool Running { get; }

    /// <summary>Milliseconds left in the current interval (derived from the clock).</summary>
    long RemainingMs { get; }

    /// <summary>Full length of the current interval, in ms.</summary>
    long DurationMs { get; }

    /// <summary>Completed work sessions in the current long-break cycle (0..LongEvery).</summary>
    int CycleCount { get; }

    /// <summary>Work sessions completed today.</summary>
    int TodayCount { get; }

    int LongEvery { get; }

    /// <summary>True while an interval just ended and is waiting for the user.</summary>
    bool AlarmRinging { get; }

    /// <summary>Current settings; the host updates this then calls <see cref="OnSettingsChanged"/>.</summary>
    Settings Settings { get; set; }

    /// <summary>Raised ~5×/sec while running so the host can refresh the ring and MM:SS.</summary>
    event Action? Tick;

    /// <summary>Raised on any discrete state change (start/pause/reset/skip/mode/alarm).</summary>
    event Action? StateChanged;

    /// <summary>Raised exactly once when an interval completes.</summary>
    event Action<IntervalEnd>? IntervalEnded;

    void Toggle();
    void Reset();
    void Skip();
    void SelectMode(Mode mode);
    void StopAlarm();
    void ClearToday();

    /// <summary>While paused, set the current interval's remaining time (snap to whole minutes).</summary>
    void AdjustRemaining(long ms);

    /// <summary>Reflect a settings change (e.g. durations) while not running.</summary>
    void OnSettingsChanged();

    /// <summary>Re-check the local-midnight rollover (call on app resume).</summary>
    void CheckDailyRollover();
}
