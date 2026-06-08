using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Tomo.Models;
using Tomo.Services;
using Tomo.Services.Localization;

namespace Tomo.ViewModels;

/// <summary>
/// Binds the <see cref="ITimerEngine"/> to the main screen: ring, MM:SS, mode tabs,
/// banner, progress dots, and controls. Mirrors the orchestration in src/App.tsx
/// (minus PiP/fullscreen). Audio + notifications hook into <see cref="ITimerEngine.IntervalEnded"/>.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly ITimerEngine _engine;
    private readonly IThemeService _theme;
    private readonly IAlarmCoordinator _alarm;
    private readonly LocalizationManager _loc = LocalizationManager.Instance;

    public MainViewModel(ITimerEngine engine, IThemeService theme, IAlarmCoordinator alarm)
    {
        _engine = engine;
        _theme = theme;
        _alarm = alarm;

        _engine.Tick += OnTick;
        _engine.StateChanged += OnStateChanged;
        _theme.ThemeChanged += () => RingChanged?.Invoke();
        _loc.PropertyChanged += (_, _) => RefreshAll();

        _alarm.Start();
        _theme.SetAccentForMode(_engine.Mode);
    }

    /// <summary>Raised when the ring needs to be redrawn (tick or theme/mode change).</summary>
    public event Action? RingChanged;

    // --- ring / time ---------------------------------------------------------

    public double Progress => _engine.DurationMs <= 0 ? 0 : (double)_engine.RemainingMs / _engine.DurationMs;

    public string TimeText
    {
        get
        {
            var total = (long)Math.Ceiling(_engine.RemainingMs / 1000.0);
            return $"{total / 60}:{total % 60:00}";
        }
    }

    public string ModeLabel => _loc[ModeKey(_engine.Mode)].ToUpperInvariant();

    // --- tabs ----------------------------------------------------------------

    public bool IsWork => _engine.Mode == Mode.Work;
    public bool IsShort => _engine.Mode == Mode.Short;
    public bool IsLong => _engine.Mode == Mode.Long;
    public string WorkTab => _loc["Mode_Work"];
    public string ShortTab => _loc["Mode_Short"];
    public string LongTab => _loc["Mode_Long"];

    // --- banner --------------------------------------------------------------

    public bool AlarmRinging => _engine.AlarmRinging;
    public string BannerHeading => _engine.AlarmRinging
        ? _loc["Alarm_Heading"]
        : _loc[IsWork ? "Focus_Heading" : "Break_Heading"];
    // While the alarm rings, the subtitle becomes a dismiss hint — tapping the card
    // stops the blinking (mirrors the web app's DismissHint replacing the subheading).
    public string BannerSub => _engine.AlarmRinging
        ? _loc["Alarm_Dismiss"]
        : _loc[IsWork ? "Focus_Sub" : "Break_Sub"];

    // --- controls ------------------------------------------------------------

    public bool Running => _engine.Running;
    /// <summary>Show the play icon when not running, the pause icon when running.</summary>
    public bool ShowPlay => !_engine.Running;
    public bool ShowPause => _engine.Running;
    private bool Started => _engine.RemainingMs < _engine.DurationMs || _engine.Running;
    public string PrimaryLabel => _engine.Running
        ? _loc["Controls_Pause"]
        : (Started ? _loc["Controls_Resume"] : _loc["Controls_Start"]);
    public string ResetLabel => _loc["Controls_Reset"];
    public string SkipLabel => _loc["Controls_Skip"];

    // --- drag-to-adjust (ring dial) -----------------------------------------
    /// <summary>Raw remaining time in ms — the ring dial captures this as its drag base.</summary>
    public long RemainingMs => _engine.RemainingMs;
    /// <summary>The ring acts as a dial only while paused and not ringing (mirrors the web app).</summary>
    public bool CanAdjust => !_engine.Running && !_engine.AlarmRinging;
    /// <summary>Set the remaining time from a ring drag; the engine snaps to whole minutes and clamps.</summary>
    public void AdjustRemaining(long ms) => _engine.AdjustRemaining(ms);

    // --- progress / today ----------------------------------------------------

    public IReadOnlyList<bool> Dots
    {
        get
        {
            var total = Math.Max(1, _engine.LongEvery);
            var filled = _engine.CycleCount % total;
            if (filled == 0 && _engine.CycleCount > 0) filled = total; // show a full row right after a long break completes
            var dots = new bool[total];
            for (var i = 0; i < total; i++) dots[i] = i < filled;
            return dots;
        }
    }

    public string TodayText
    {
        get
        {
            var n = _engine.TodayCount;
            var key = n == 1 ? "Progress_Pomodoros" : "Progress_Pomodoros_Other";
            return _loc.Format(key, n);
        }
    }

    public string ThemeGlyph => _theme.Theme == "dark" ? "☀" : "☾";

    // --- commands ------------------------------------------------------------

    [RelayCommand]
    private void Toggle() => _engine.Toggle();

    [RelayCommand]
    private void Reset() => _engine.Reset();

    [RelayCommand]
    private void Skip() => _engine.Skip();

    /// <summary>
    /// Dismiss the ringing alarm. Bound to a tap anywhere on the timer card (the web
    /// app's tap-to-dismiss), so it's a no-op when nothing is ringing — that keeps an
    /// ordinary card tap (e.g. on the ring) harmless.
    /// </summary>
    [RelayCommand]
    private void StopAlarm()
    {
        if (!_engine.AlarmRinging) return;
        _alarm.StopAlarm();
        _engine.StopAlarm();
    }

    [RelayCommand]
    private void ClearToday() => _engine.ClearToday();

    [RelayCommand]
    private void SelectMode(string mode)
    {
        var m = mode switch { "short" => Mode.Short, "long" => Mode.Long, _ => Mode.Work };
        _engine.SelectMode(m);
    }

    [RelayCommand]
    private void ToggleTheme() => _theme.Toggle();

    [RelayCommand]
    private async Task OpenSettings() => await Shell.Current.GoToAsync("settings");

    // --- engine wiring -------------------------------------------------------

    private void OnTick()
    {
        OnPropertyChanged(nameof(TimeText));
        OnPropertyChanged(nameof(Progress));
        RingChanged?.Invoke();
    }

    private void OnStateChanged()
    {
        _theme.SetAccentForMode(_engine.Mode);
        RefreshAll();
        RingChanged?.Invoke();
    }

    /// <summary>Re-check rollover and refresh after the app returns to the foreground.</summary>
    public void OnResumed()
    {
        _engine.CheckDailyRollover();
        RefreshAll();
        RingChanged?.Invoke();
    }

    private void RefreshAll() => OnPropertyChanged(string.Empty);

    private static string ModeKey(Mode m) => m switch
    {
        Mode.Short => "Mode_Short",
        Mode.Long => "Mode_Long",
        _ => "Mode_Work",
    };
}
