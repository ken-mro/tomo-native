namespace Tomo.Services;

/// <summary>
/// Time abstraction so the timer engine is unit-testable with a fake clock.
/// <see cref="NowMs"/> is a monotonic-enough epoch-ms used for the drift-free
/// countdown; <see cref="LocalToday"/> is the local calendar date used for the
/// daily-count rollover (mirrors todayISO() in src/lib/storage.ts).
/// </summary>
public interface IClock
{
    long NowMs { get; }
    DateTime LocalNow { get; }
    string LocalToday => LocalNow.ToString("yyyy-MM-dd");
}

public sealed class SystemClock : IClock
{
    public long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    public DateTime LocalNow => DateTime.Now;
}
