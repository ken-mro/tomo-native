namespace Tomo.Services;

/// <summary>
/// A repeating tick source the timer engine uses only to refresh the UI and detect
/// completion — it never accumulates time (the countdown is derived from the clock).
/// Abstracted so production can back it with a MAUI dispatcher timer while tests use
/// a fake that advances manually.
/// </summary>
public interface ITimerTicker
{
    void Start(TimeSpan interval, Action onTick);
    void Stop();
}
