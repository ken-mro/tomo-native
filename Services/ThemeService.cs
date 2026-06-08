using System.Globalization;
using Tomo.Models;
using Tomo.Services;

namespace Tomo.Services;

public interface IThemeService
{
    string Theme { get; }            // "light" | "dark"
    void Initialize();               // apply persisted theme (or OS default)
    void SetTheme(string theme);     // apply + persist
    void Toggle();
    void SetAccentForMode(Mode mode);
    event Action? ThemeChanged;
}

/// <summary>
/// Drives both theming axes by swapping resource-dictionary entries that the UI
/// consumes via DynamicResource — mirroring how src/styles.css swaps CSS variables.
/// Axis 1: light/dark token palette. Axis 2: the work/break mode-tint accent.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private readonly IPreferencesStore _store;

    public ThemeService(IPreferencesStore store) => _store = store;

    public string Theme { get; private set; } = "light";

    public event Action? ThemeChanged;

    private static readonly Dictionary<string, string> Light = new()
    {
        ["Bg"] = "#fdeae0", ["Bg2"] = "#fff3ec", ["Surface"] = "#ffffff", ["Surface2"] = "#fff6f1",
        ["TextColor"] = "#3a2a28", ["TextSoft"] = "#927a73", ["Track"] = "#143a2a28", ["BorderColor"] = "#1a3a2a28",
    };

    private static readonly Dictionary<string, string> Dark = new()
    {
        ["Bg"] = "#2e2a39", ["Bg2"] = "#353044", ["Surface"] = "#3a3449", ["Surface2"] = "#332e41",
        ["TextColor"] = "#f7efea", ["TextSoft"] = "#b3a9c0", ["Track"] = "#1affffff", ["BorderColor"] = "#1affffff",
    };

    public void Initialize()
    {
        var persisted = _store.LoadTheme();
        var theme = persisted is "light" or "dark"
            ? persisted
            : (Application.Current?.RequestedTheme == AppTheme.Dark ? "dark" : "light");
        Apply(theme);
    }

    public void SetTheme(string theme)
    {
        if (theme is not ("light" or "dark")) theme = "light";
        Apply(theme);
        _store.SaveTheme(theme);
    }

    public void Toggle() => SetTheme(Theme == "dark" ? "light" : "dark");

    public void SetAccentForMode(Mode mode)
    {
        var (accent, dark) = mode.IsBreak() ? ("#5fb85c", "#3e9a4a") : ("#f0564b", "#d8453b");
        SetColor("Accent", accent);
        SetColor("AccentDark", dark);
    }

    private void Apply(string theme)
    {
        Theme = theme;
        var palette = theme == "dark" ? Dark : Light;
        foreach (var (key, hex) in palette) SetColor(key, hex);
        if (Application.Current is { } app)
            app.UserAppTheme = theme == "dark" ? AppTheme.Dark : AppTheme.Light;
        ThemeChanged?.Invoke();
    }

    private static void SetColor(string key, string hex)
    {
        if (Application.Current?.Resources is { } res)
            res[key] = Color.FromArgb(hex);
    }
}
