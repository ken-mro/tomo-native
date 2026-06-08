using Tomo.Models;
using Tomo.Services;

namespace Tomo.Core.Tests;

/// <summary>A clock whose time is advanced manually by tests.</summary>
public sealed class FakeClock : IClock
{
    public long NowMs { get; set; }
    public DateTime LocalNow { get; set; } = new(2026, 6, 6, 9, 0, 0, DateTimeKind.Local);

    public void Advance(long ms)
    {
        NowMs += ms;
        LocalNow = LocalNow.AddMilliseconds(ms);
    }
}

/// <summary>A ticker that fires only when the test calls <see cref="Fire"/>.</summary>
public sealed class FakeTicker : ITimerTicker
{
    private Action? _onTick;
    public bool Running { get; private set; }

    public void Start(TimeSpan interval, Action onTick)
    {
        _onTick = onTick;
        Running = true;
    }

    public void Stop()
    {
        Running = false;
        _onTick = null;
    }

    /// <summary>Simulate one timer tick (no-op if stopped).</summary>
    public void Fire() => _onTick?.Invoke();
}

/// <summary>In-memory store; stats round-trip with rollover applied on load.</summary>
public sealed class FakeStore : IPreferencesStore
{
    public Settings Settings = new();
    public Stats Stored = new() { Date = "", TodayCount = 0, CycleCount = 0 };
    private string? _theme;
    private string? _lang;

    public Settings LoadSettings() => Settings;
    public void SaveSettings(Settings settings) => Settings = settings;

    public Stats LoadStats(string today)
    {
        if (Stored.Date != today)
            return new Stats { Date = today, TodayCount = 0, CycleCount = Stored.CycleCount };
        return new Stats { Date = Stored.Date, TodayCount = Stored.TodayCount, CycleCount = Stored.CycleCount };
    }

    public void SaveStats(Stats stats) => Stored = stats;
    public string? LoadTheme() => _theme;
    public void SaveTheme(string theme) => _theme = theme;
    public string? LoadLanguage() => _lang;
    public void SaveLanguage(string code) => _lang = code;
}
