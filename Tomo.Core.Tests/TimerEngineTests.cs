using Tomo.Models;
using Tomo.Services;

namespace Tomo.Core.Tests;

public class TimerEngineTests
{
    private static (TimerEngine engine, FakeClock clock, FakeTicker ticker, FakeStore store) Build(
        Action<Settings>? configure = null)
    {
        var clock = new FakeClock();
        var ticker = new FakeTicker();
        var store = new FakeStore();
        configure?.Invoke(store.Settings);
        var engine = new TimerEngine(clock, ticker, store);
        return (engine, clock, ticker, store);
    }

    [Fact]
    public void Starts_in_work_mode_with_full_duration()
    {
        var (engine, _, _, _) = Build(s => s.WorkMin = 25);
        Assert.Equal(Mode.Work, engine.Mode);
        Assert.False(engine.Running);
        Assert.Equal(25 * 60_000L, engine.RemainingMs);
        Assert.Equal(25 * 60_000L, engine.DurationMs);
    }

    [Fact]
    public void Countdown_is_drift_free_derived_from_clock()
    {
        var (engine, clock, ticker, _) = Build(s => s.WorkMin = 1);
        engine.Toggle(); // start (1 min)
        Assert.True(engine.Running);

        clock.Advance(15_000);
        ticker.Fire();
        Assert.Equal(45_000, engine.RemainingMs);

        // A delayed tick must not accumulate error: remaining tracks the clock exactly.
        clock.Advance(40_000);
        ticker.Fire();
        Assert.Equal(5_000, engine.RemainingMs);
    }

    [Fact]
    public void Pause_snapshots_remaining_and_resume_continues()
    {
        var (engine, clock, ticker, _) = Build(s => s.WorkMin = 1);
        engine.Toggle();
        clock.Advance(20_000);
        ticker.Fire();
        engine.Toggle(); // pause
        Assert.False(engine.Running);
        Assert.Equal(40_000, engine.RemainingMs);

        clock.Advance(99_000); // time passes while paused — must not change remaining
        Assert.Equal(40_000, engine.RemainingMs);

        engine.Toggle(); // resume
        clock.Advance(10_000);
        ticker.Fire();
        Assert.Equal(30_000, engine.RemainingMs);
    }

    [Fact]
    public void Work_completion_advances_to_short_and_counts()
    {
        var (engine, clock, ticker, _) = Build(s => { s.WorkMin = 1; s.LongEvery = 4; });
        engine.Toggle();
        clock.Advance(60_000);
        ticker.Fire();

        Assert.Equal(Mode.Short, engine.Mode);
        Assert.Equal(1, engine.TodayCount);
        Assert.Equal(1, engine.CycleCount);
        Assert.False(engine.Running); // auto-start off by default → waits
        Assert.True(engine.AlarmRinging);
    }

    [Fact]
    public void Every_nth_work_completion_is_a_long_break_then_cycle_resets()
    {
        var (engine, clock, ticker, _) = Build(s =>
        {
            s.WorkMin = 1; s.ShortMin = 1; s.LongMin = 1; s.LongEvery = 2;
            s.AutoStartBreaks = true; s.AutoStartPomodoros = true;
        });

        // work#1 -> short (cycle 1)
        engine.Toggle(); clock.Advance(60_000); ticker.Fire();
        Assert.Equal(Mode.Short, engine.Mode);
        Assert.Equal(1, engine.CycleCount);

        // short -> work (auto)
        clock.Advance(60_000); ticker.Fire();
        Assert.Equal(Mode.Work, engine.Mode);

        // work#2 -> long (cycle 2, % longEvery==0)
        clock.Advance(60_000); ticker.Fire();
        Assert.Equal(Mode.Long, engine.Mode);
        Assert.Equal(2, engine.CycleCount);
        Assert.Equal(2, engine.TodayCount);

        // long -> work, cycle resets to 0
        clock.Advance(60_000); ticker.Fire();
        Assert.Equal(Mode.Work, engine.Mode);
        Assert.Equal(0, engine.CycleCount);
    }

    [Fact]
    public void Auto_start_breaks_runs_next_interval_without_alarm()
    {
        var (engine, clock, ticker, _) = Build(s => { s.WorkMin = 1; s.AutoStartBreaks = true; });
        engine.Toggle();
        clock.Advance(60_000);
        ticker.Fire();

        Assert.Equal(Mode.Short, engine.Mode);
        Assert.True(engine.Running);
        Assert.False(engine.AlarmRinging);
    }

    [Fact]
    public void Skip_moves_to_next_without_counting()
    {
        var (engine, _, _, _) = Build(s => s.WorkMin = 25);
        engine.Skip();
        Assert.Equal(Mode.Short, engine.Mode);
        Assert.Equal(0, engine.TodayCount);
        Assert.False(engine.Running);
    }

    [Fact]
    public void Reset_refills_current_mode_duration()
    {
        var (engine, clock, ticker, _) = Build(s => s.WorkMin = 1);
        engine.Toggle();
        clock.Advance(30_000);
        ticker.Fire();
        engine.Reset();
        Assert.False(engine.Running);
        Assert.Equal(60_000, engine.RemainingMs);
    }

    [Fact]
    public void IntervalEnded_fires_once_with_payload()
    {
        var (engine, clock, ticker, _) = Build(s => s.WorkMin = 1);
        var events = new List<IntervalEnd>();
        engine.IntervalEnded += e => events.Add(e);

        engine.Toggle();
        clock.Advance(60_000);
        ticker.Fire();
        ticker.Fire(); // extra fire must not double-complete (ticker stopped)

        Assert.Single(events);
        Assert.Equal(Mode.Work, events[0].From);
        Assert.Equal(Mode.Short, events[0].To);
        Assert.False(events[0].AutoStarted);
    }

    [Fact]
    public void ClearToday_zeroes_counts()
    {
        var (engine, clock, ticker, _) = Build(s => { s.WorkMin = 1; s.AutoStartPomodoros = true; s.AutoStartBreaks = true; });
        engine.Toggle();
        clock.Advance(60_000); ticker.Fire(); // work -> short, count 1
        engine.ClearToday();
        Assert.Equal(0, engine.TodayCount);
        Assert.Equal(0, engine.CycleCount);
    }

    [Fact]
    public void Daily_rollover_resets_today_but_keeps_cycle()
    {
        var (engine, clock, ticker, store) = Build(s => { s.WorkMin = 1; s.LongEvery = 4; });
        engine.Toggle();
        clock.Advance(60_000); ticker.Fire(); // todayCount=1, cycleCount=1, saved under today
        Assert.Equal(1, engine.TodayCount);

        clock.LocalNow = clock.LocalNow.AddDays(1); // cross local midnight
        engine.CheckDailyRollover();

        Assert.Equal(0, engine.TodayCount);
        Assert.Equal(1, engine.CycleCount);
    }

    [Fact]
    public void AdjustRemaining_snaps_to_minute_and_is_ignored_while_running()
    {
        var (engine, clock, ticker, _) = Build(s => s.WorkMin = 25);
        engine.AdjustRemaining(14 * 60_000 + 59_000); // 14:59 -> snaps to 15:00
        Assert.Equal(15 * 60_000L, engine.RemainingMs);

        engine.Toggle();
        clock.Advance(1000); ticker.Fire();
        engine.AdjustRemaining(2 * 60_000); // ignored while running
        Assert.NotEqual(2 * 60_000L, engine.RemainingMs);
    }
}
