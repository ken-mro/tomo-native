using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Tomo.Models;
using Tomo.Services;
using Tomo.Services.Localization;

namespace Tomo.ViewModels;

/// <summary>
/// Backs the Settings sheet. Every change updates the <see cref="Settings"/> model,
/// persists it, and pushes it into the running <see cref="ITimerEngine"/> — matching
/// the auto-save behavior of the web app's settings panel.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IPreferencesStore _store;
    private readonly ITimerEngine _engine;
    private readonly IThemeService _theme;
    private readonly IAudioService _audio;
    private readonly ICustomSoundStore _customStore;
    private readonly LocalizationManager _loc = LocalizationManager.Instance;

    private readonly Settings _settings;
    private bool _loading;

    public SettingsViewModel(IPreferencesStore store, ITimerEngine engine, IThemeService theme,
        IAudioService audio, ICustomSoundStore customStore)
    {
        _store = store;
        _engine = engine;
        _theme = theme;
        _audio = audio;
        _customStore = customStore;
        _settings = engine.Settings;

        _loading = true;
        WorkMin = _settings.WorkMin;
        ShortMin = _settings.ShortMin;
        LongMin = _settings.LongMin;
        LongEvery = _settings.LongEvery;
        AutoStartBreaks = _settings.AutoStartBreaks;
        AutoStartPomodoros = _settings.AutoStartPomodoros;
        TickingEnabled = _settings.TickingEnabled;
        BackgroundAlarm = _settings.BackgroundAlarm;
        VolumePercent = Math.Round(_settings.Volume * 100);
        ThemeChoice = _theme.Theme;
        CurrentLanguage = _loc.Language;
        _loading = false;

        BuildSoundList();
    }

    // --- timers ---
    [ObservableProperty] private int workMin;
    [ObservableProperty] private int shortMin;
    [ObservableProperty] private int longMin;
    [ObservableProperty] private int longEvery;
    partial void OnWorkMinChanged(int value) { _settings.WorkMin = Math.Clamp(value, 1, 180); Persist(); }
    partial void OnShortMinChanged(int value) { _settings.ShortMin = Math.Clamp(value, 1, 60); Persist(); }
    partial void OnLongMinChanged(int value) { _settings.LongMin = Math.Clamp(value, 1, 60); Persist(); }
    partial void OnLongEveryChanged(int value) { _settings.LongEvery = Math.Clamp(value, 1, 12); Persist(); }

    // --- behavior ---
    [ObservableProperty] private bool autoStartBreaks;
    [ObservableProperty] private bool autoStartPomodoros;
    [ObservableProperty] private bool tickingEnabled;
    [ObservableProperty] private bool backgroundAlarm;
    partial void OnAutoStartBreaksChanged(bool value) { _settings.AutoStartBreaks = value; Persist(); }
    partial void OnAutoStartPomodorosChanged(bool value) { _settings.AutoStartPomodoros = value; Persist(); }
    partial void OnTickingEnabledChanged(bool value) { _settings.TickingEnabled = value; Persist(); }
    partial void OnBackgroundAlarmChanged(bool value) { _settings.BackgroundAlarm = value; Persist(); }

    // --- sound ---
    [ObservableProperty] private double volumePercent;
    partial void OnVolumePercentChanged(double value) { _settings.Volume = Math.Clamp(value / 100.0, 0, 1); Persist(); }

    public ObservableCollection<SoundRow> Sounds { get; } = new();

    // --- appearance ---
    [ObservableProperty] private string themeChoice = "light";
    partial void OnThemeChoiceChanged(string value)
    {
        if (_loading) return;
        _theme.SetTheme(value);
    }

    public IReadOnlyList<LanguageOption> Languages { get; } = new[]
    {
        new LanguageOption("en", "English"),
        new LanguageOption("ja", "日本語"),
        new LanguageOption("zh", "中文"),
        new LanguageOption("es", "Español"),
    };

    [ObservableProperty] private string currentLanguage = "en";

    [RelayCommand]
    private void SetLanguage(string code)
    {
        if (string.IsNullOrEmpty(code)) return;
        _loc.SetLanguage(code);
        _store.SaveLanguage(code);
        CurrentLanguage = code;
        BuildSoundList(); // refresh localized sound names
    }

    // --- commands ---
    [RelayCommand]
    private async Task Preview(string soundId) => await _audio.PreviewAsync(soundId, _settings.Volume);

    [RelayCommand]
    private void SelectSound(string soundId)
    {
        _settings.Sound = soundId;
        Persist();
        RefreshSoundSelection();
    }

    [RelayCommand]
    private async Task Upload()
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Choose an alarm sound" });
            if (file is null) return;
            await using var stream = await file.OpenReadAsync();
            await _customStore.ImportAsync(stream, file.FileName);
            _settings.Sound = SoundOption.CustomId;
            Persist();
            BuildSoundList();
        }
        catch { /* user cancelled or unreadable */ }
    }

    [RelayCommand]
    private void DeleteCustom()
    {
        _customStore.Delete();
        if (_settings.Sound == SoundOption.CustomId)
        {
            _settings.Sound = SoundOption.FallbackId;
            Persist();
        }
        BuildSoundList();
    }

    [RelayCommand]
    private void SetTheme(string theme)
    {
        ThemeChoice = theme; // triggers OnThemeChoiceChanged → applies + persists
        OnPropertyChanged(nameof(ThemeChoice));
    }

    [RelayCommand]
    private async Task Close() => await Shell.Current.GoToAsync("..");

    // --- helpers ---
    private void Persist()
    {
        if (_loading) return;
        _store.SaveSettings(_settings);
        _engine.Settings = _settings;
        _engine.OnSettingsChanged();
    }

    private void BuildSoundList()
    {
        Sounds.Clear();
        foreach (var s in SoundOption.BuiltIn)
            Sounds.Add(new SoundRow(s.Id, _loc[s.NameKey], false, _settings.Sound == s.Id));
        if (_customStore.HasCustom)
        {
            var name = _customStore.Name ?? _loc["Sounds_Custom"];
            Sounds.Add(new SoundRow(SoundOption.CustomId, name, true, _settings.Sound == SoundOption.CustomId));
        }
    }

    private void RefreshSoundSelection()
    {
        foreach (var row in Sounds) row.IsSelected = row.Id == _settings.Sound;
    }
}

public sealed partial class SoundRow : ObservableObject
{
    public SoundRow(string id, string name, bool isCustom, bool isSelected)
    {
        Id = id;
        Name = name;
        IsCustom = isCustom;
        this.isSelected = isSelected;
    }

    public string Id { get; }
    public string Name { get; }
    public bool IsCustom { get; }
    [ObservableProperty] private bool isSelected;
}

public sealed record LanguageOption(string Code, string Display);
