using Tomo.Services;

namespace Tomo.Services;

/// <summary>
/// Production <see cref="ITimerTicker"/> backed by a MAUI dispatcher timer, so ticks
/// run on the UI thread and the engine can update bound properties safely.
/// </summary>
public sealed class DispatcherTimerTicker : ITimerTicker
{
    private readonly IDispatcher _dispatcher;
    private IDispatcherTimer? _timer;

    public DispatcherTimerTicker(IDispatcher dispatcher) => _dispatcher = dispatcher;

    public void Start(TimeSpan interval, Action onTick)
    {
        Stop();
        var timer = _dispatcher.CreateTimer();
        timer.Interval = interval;
        timer.IsRepeating = true;
        timer.Tick += (_, _) => onTick();
        _timer = timer;
        timer.Start();
    }

    public void Stop()
    {
        _timer?.Stop();
        _timer = null;
    }
}
