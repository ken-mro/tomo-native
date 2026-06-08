using Tomo.Models;

namespace Tomo.Services;

/// <summary>
/// Drift-free Pomodoro state machine — a faithful C# port of src/hooks/useTimer.ts.
/// The displayed remaining time is always <c>EndTime - Now</c> (or a snapshot while
/// paused), so it never drifts even if ticks are delayed or the app is suspended.
/// </summary>
public sealed class TimerEngine : ITimerEngine
{
    private const long MinRemainingMs = 60_000;          // drag bound: 1 minute
    private const long MaxRemainingMs = 180 * 60_000;    // drag bound: 3 hours
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(200);

    private readonly IClock _clock;
    private readonly ITimerTicker _ticker;
    private readonly IPreferencesStore _store;

    private long? _endTimeMs;       // absolute end, or null when not running
    private long _remainingSnapshot; // remaining while paused
    private bool _ticking;

    public TimerEngine(IClock clock, ITimerTicker ticker, IPreferencesStore store)
    {
        _clock = clock;
        _ticker = ticker;
        _store = store;

        Settings = _store.LoadSettings();
        var stats = _store.LoadStats(_clock.LocalToday);
        CycleCount = stats.CycleCount;
        TodayCount = stats.TodayCount;
        _remainingSnapshot = DurationFor(Mode.Work);
    }

    public Settings Settings { get; set; }

    public Mode Mode { get; private set; } = Mode.Work;
    public bool Running { get; private set; }
    public int CycleCount { get; private set; }
    public int TodayCount { get; private set; }
    public bool AlarmRinging { get; private set; }

    public int LongEvery => Math.Max(1, Settings.LongEvery);
    public long DurationMs => DurationFor(Mode);

    public long RemainingMs =>
        Running && _endTimeMs is { } end ? Math.Max(0, end - _clock.NowMs) : _remainingSnapshot;

    public event Action? Tick;
    public event Action? StateChanged;
    public event Action<IntervalEnd>? IntervalEnded;

    private static long MinToMs(int min) => Math.Max(1, min) * 60_000L;

    private long DurationFor(Mode m) => m switch
    {
        Mode.Work => MinToMs(Settings.WorkMin),
        Mode.Short => MinToMs(Settings.ShortMin),
        _ => MinToMs(Settings.LongMin),
    };

    // --- countdown driver ----------------------------------------------------

    private void StartTicking()
    {
        if (_ticking) return;
        _ticking = true;
        _ticker.Start(TickInterval, OnTick);
    }

    private void StopTicking()
    {
        if (!_ticking) return;
        _ticking = false;
        _ticker.Stop();
    }

    private void OnTick()
    {
        if (_endTimeMs is { } end && _clock.NowMs >= end)
        {
            // Stop immediately so completion fires exactly once even under load
            // (mirrors the clearInterval guard in the source).
            StopTicking();
            Complete();
        }
        else
        {
            Tick?.Invoke();
        }
    }

    // --- completion / cycle / auto-start (port of handleComplete) ------------

    private void Complete()
    {
        var from = Mode;
        Mode to;
        if (from == Mode.Work)
        {
            var nextCycle = CycleCount + 1;
            to = nextCycle % LongEvery == 0 ? Mode.Long : Mode.Short;
            CycleCount = nextCycle;
            TodayCount++;
        }
        else
        {
            to = Mode.Work;
            if (from == Mode.Long) CycleCount = 0;
        }

        var autoStarted = to == Mode.Work ? Settings.AutoStartPomodoros : Settings.AutoStartBreaks;
        var nextDur = DurationFor(to);
        Mode = to;
        _remainingSnapshot = nextDur;

        if (autoStarted)
        {
            _endTimeMs = _clock.NowMs + nextDur;
            Running = true;
            AlarmRinging = false;
            StartTicking();
        }
        else
        {
            _endTimeMs = null;
            Running = false;
            AlarmRinging = true;
        }

        PersistStats();
        IntervalEnded?.Invoke(new IntervalEnd(from, to, autoStarted));
        StateChanged?.Invoke();
    }

    private void PersistStats() =>
        _store.SaveStats(new Stats { Date = _clock.LocalToday, TodayCount = TodayCount, CycleCount = CycleCount });

    // --- commands ------------------------------------------------------------

    public void Toggle()
    {
        AlarmRinging = false;
        if (Running)
        {
            _remainingSnapshot = _endTimeMs is { } end ? Math.Max(0, end - _clock.NowMs) : _remainingSnapshot;
            _endTimeMs = null;
            Running = false;
            StopTicking();
        }
        else
        {
            var left = _remainingSnapshot > 0 ? _remainingSnapshot : DurationFor(Mode);
            _remainingSnapshot = left;
            _endTimeMs = _clock.NowMs + left;
            Running = true;
            StartTicking();
        }
        StateChanged?.Invoke();
    }

    public void Reset()
    {
        AlarmRinging = false;
        Running = false;
        StopTicking();
        _endTimeMs = null;
        _remainingSnapshot = DurationFor(Mode);
        StateChanged?.Invoke();
    }

    public void Skip()
    {
        AlarmRinging = false;
        StopTicking();
        var to = Mode == Mode.Work ? Mode.Short : Mode.Work;
        Mode = to;
        Running = false;
        _endTimeMs = null;
        _remainingSnapshot = DurationFor(to);
        StateChanged?.Invoke();
    }

    public void SelectMode(Mode m)
    {
        AlarmRinging = false;
        StopTicking();
        Mode = m;
        Running = false;
        _endTimeMs = null;
        _remainingSnapshot = DurationFor(m);
        StateChanged?.Invoke();
    }

    public void StopAlarm()
    {
        if (!AlarmRinging) return;
        AlarmRinging = false;
        StateChanged?.Invoke();
    }

    public void ClearToday()
    {
        TodayCount = 0;
        CycleCount = 0;
        PersistStats();
        StateChanged?.Invoke();
    }

    public void AdjustRemaining(long ms)
    {
        if (Running) return; // can't edit a live countdown
        var snapped = (long)Math.Round(ms / 60_000.0) * 60_000;
        _remainingSnapshot = Math.Clamp(snapped, MinRemainingMs, MaxRemainingMs);
        StateChanged?.Invoke();
    }

    public void OnSettingsChanged()
    {
        if (!Running) _remainingSnapshot = DurationFor(Mode);
        StateChanged?.Invoke();
    }

    public void CheckDailyRollover()
    {
        var today = _clock.LocalToday;
        var stats = _store.LoadStats(today); // applies rollover
        if (stats.TodayCount != TodayCount || stats.CycleCount != CycleCount)
        {
            TodayCount = stats.TodayCount;
            CycleCount = stats.CycleCount;
            StateChanged?.Invoke();
        }
    }
}
