using Plugin.Maui.Audio;
using Tomo.Models;

namespace Tomo.Services;

/// <summary>
/// Plays alarms, previews, and the optional ticking via Plugin.Maui.Audio. Built-in
/// sounds load from bundled Resources/Raw; the custom sound loads from app data.
/// Ports the playback behavior of src/lib/sounds.ts (looping alarm + soft tick).
/// </summary>
public sealed class AudioService : IAudioService
{
    private readonly IAudioManager _audio;
    private readonly ICustomSoundStore _customStore;
    private readonly IDispatcher _dispatcher;

    private IAudioPlayer? _alarm;
    private IAudioPlayer? _preview;
    private IAudioPlayer? _tick;
    private IDispatcherTimer? _tickTimer;

    public AudioService(IAudioManager audio, ICustomSoundStore customStore, IDispatcher dispatcher)
    {
        _audio = audio;
        _customStore = customStore;
        _dispatcher = dispatcher;
    }

    public async Task PlayAlarmAsync(string soundId, double volume, bool loop)
    {
        StopAlarm();
        var stream = await OpenSoundAsync(soundId);
        if (stream is null) return;
        var player = _audio.CreatePlayer(stream);
        player.Volume = Math.Clamp(volume, 0, 1);
        player.Loop = loop;
        player.PlaybackEnded += (_, _) => { if (!loop) DisposeAlarm(); };
        _alarm = player;
        player.Play();
    }

    public void StopAlarm() => DisposeAlarm();

    public async Task PreviewAsync(string soundId, double volume)
    {
        _preview?.Stop();
        _preview?.Dispose();
        _preview = null;
        var stream = await OpenSoundAsync(soundId);
        if (stream is null) return;
        var player = _audio.CreatePlayer(stream);
        player.Volume = Math.Clamp(volume, 0, 1);
        _preview = player;
        player.Play();
    }

    public void StartTicking(double volume)
    {
        StopTicking();
        var vol = Math.Clamp(volume * 0.15, 0, 1); // soft, like the web ticking
        _tickTimer = _dispatcher.CreateTimer();
        _tickTimer.Interval = TimeSpan.FromSeconds(1);
        _tickTimer.IsRepeating = true;
        _tickTimer.Tick += async (_, _) => await PlayTickAsync(vol);
        _tickTimer.Start();
    }

    public void StopTicking()
    {
        _tickTimer?.Stop();
        _tickTimer = null;
        _tick?.Dispose();
        _tick = null;
    }

    private async Task PlayTickAsync(double volume)
    {
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("tick.wav");
            _tick?.Dispose();
            _tick = _audio.CreatePlayer(stream);
            _tick.Volume = volume;
            _tick.Play();
        }
        catch { /* tick is best-effort */ }
    }

    private async Task<Stream?> OpenSoundAsync(string soundId)
    {
        try
        {
            if (soundId == SoundOption.CustomId)
            {
                var path = _customStore.FilePath;
                if (path is not null && File.Exists(path)) return File.OpenRead(path);
                soundId = SoundOption.FallbackId; // missing custom → fall back to bell
            }

            var option = SoundOption.BuiltIn.FirstOrDefault(s => s.Id == soundId)
                         ?? SoundOption.BuiltIn[0];
            return await FileSystem.OpenAppPackageFileAsync(option.RawFile!);
        }
        catch
        {
            return null;
        }
    }

    private void DisposeAlarm()
    {
        _alarm?.Stop();
        _alarm?.Dispose();
        _alarm = null;
    }
}
