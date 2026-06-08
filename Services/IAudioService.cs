namespace Tomo.Services;

/// <summary>
/// Plays the alarm, the per-sound preview, and the optional ticking. Implemented in
/// Phase 5 with Plugin.Maui.Audio; a stub keeps Settings/preview wired until then.
/// </summary>
public interface IAudioService
{
    /// <summary>Play the selected alarm; loop until <see cref="StopAlarm"/>.</summary>
    Task PlayAlarmAsync(string soundId, double volume, bool loop);

    void StopAlarm();

    /// <summary>Play a sound once, for the Settings preview buttons.</summary>
    Task PreviewAsync(string soundId, double volume);

    void StartTicking(double volume);
    void StopTicking();
}

/// <summary>No-op stand-in used until the real AudioService lands in Phase 5.</summary>
public sealed class NoopAudioService : IAudioService
{
    public Task PlayAlarmAsync(string soundId, double volume, bool loop) => Task.CompletedTask;
    public void StopAlarm() { }
    public Task PreviewAsync(string soundId, double volume) => Task.CompletedTask;
    public void StartTicking(double volume) { }
    public void StopTicking() { }
}
