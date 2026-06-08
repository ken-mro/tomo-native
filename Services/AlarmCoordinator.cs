using Tomo.Models;
using Tomo.Services.Localization;

namespace Tomo.Services;

/// <summary>
/// Orchestrates audio + notifications around the timer engine, replacing the web
/// app's handleIntervalEnd + alarmScheduler. On start/resume it schedules the
/// end-time notification and (for work) the ticking; on completion it plays the
/// alarm (looping until stopped when the user must acknowledge).
/// </summary>
public sealed class AlarmCoordinator : IAlarmCoordinator
{
    private readonly ITimerEngine _engine;
    private readonly IAudioService _audio;
    private readonly INotifier _notifications;
    private readonly IClock _clock;
    private readonly LocalizationManager _loc = LocalizationManager.Instance;

    private bool _permissionRequested;
    private bool _started;

    public AlarmCoordinator(ITimerEngine engine, IAudioService audio,
        INotifier notifications, IClock clock)
    {
        _engine = engine;
        _audio = audio;
        _notifications = notifications;
        _clock = clock;
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        _engine.StateChanged += OnStateChanged;
        _engine.IntervalEnded += OnIntervalEnded;
    }

    public void StopAlarm() => _audio.StopAlarm();

    private void OnStateChanged()
    {
        var s = _engine.Settings;

        // Ticking: only while actively working, if enabled.
        if (_engine.Running && _engine.Mode == Mode.Work && s.TickingEnabled)
            _audio.StartTicking(s.Volume);
        else
            _audio.StopTicking();

        // Background alert: schedule the end-time notification while running, cancel otherwise.
        if (_engine.Running)
        {
            EnsurePermission();
            var endLocal = _clock.LocalNow.AddMilliseconds(_engine.RemainingMs);
            var (title, body) = NextTitle(_engine.Mode);
            _ = _notifications.ScheduleEndAsync(endLocal, title, body);
        }
        else
        {
            _notifications.Cancel();
        }
    }

    private void OnIntervalEnded(IntervalEnd e)
    {
        _audio.StopTicking();
        var s = _engine.Settings;
        // Loop the alarm until the user acknowledges; one-shot if the next interval auto-started.
        _ = _audio.PlayAlarmAsync(s.Sound, s.Volume, loop: !e.AutoStarted);
    }

    private void EnsurePermission()
    {
        if (_permissionRequested) return;
        _permissionRequested = true;
        _ = _notifications.RequestPermissionAsync();
    }

    /// <summary>Title/body for when the CURRENT mode ends (i.e. what's coming next).</summary>
    private (string title, string body) NextTitle(Mode current) =>
        current == Mode.Work
            ? (_loc["Notify_BreakTitle"], _loc["Notify_BreakBody"])
            : (_loc["Notify_WorkTitle"], _loc["Notify_WorkBody"]);
}
