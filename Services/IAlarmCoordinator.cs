namespace Tomo.Services;

/// <summary>
/// Bridges the timer engine to the platform: plays the alarm and ticking, and
/// schedules/cancels the background end-time notification. Self-subscribes to the
/// engine, so the UI only needs to ask it to stop the alarm (the Stop button).
/// </summary>
public interface IAlarmCoordinator
{
    /// <summary>Begin observing the timer engine (called once at startup).</summary>
    void Start();

    /// <summary>Silence a ringing alarm (the Stop-alarm control).</summary>
    void StopAlarm();
}

public sealed class NoopAlarmCoordinator : IAlarmCoordinator
{
    public void Start() { }
    public void StopAlarm() { }
}
