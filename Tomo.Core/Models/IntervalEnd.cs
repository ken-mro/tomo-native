namespace Tomo.Models;

/// <summary>
/// Payload raised when an interval completes. Mirrors the source app's
/// <c>IntervalEnd</c> (src/hooks/useTimer.ts): which mode just ended, which is next,
/// and whether the next interval auto-started.
/// </summary>
/// <param name="From">The mode that just ended.</param>
/// <param name="To">The mode now active.</param>
/// <param name="AutoStarted">True if the next interval started automatically.</param>
public readonly record struct IntervalEnd(Mode From, Mode To, bool AutoStarted);
