namespace Tomo.Models;

/// <summary>The three Pomodoro interval kinds. Mirrors the source app's <c>Mode</c> union.</summary>
public enum Mode
{
    Work,
    Short,
    Long,
}

public static class ModeExtensions
{
    /// <summary>True for the two break modes (short/long), which share the leaf accent.</summary>
    public static bool IsBreak(this Mode mode) => mode is Mode.Short or Mode.Long;
}
