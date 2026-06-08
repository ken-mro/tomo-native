using System.Globalization;
using Tomo.Services;
using Tomo.Services.Localization;

namespace Tomo;

public partial class App : Application
{
    private readonly IThemeService _theme;
    private readonly IPreferencesStore _store;

    public App(IThemeService theme, IPreferencesStore store)
    {
        InitializeComponent();
        _theme = theme;
        _store = store;

        // Apply persisted theme (or OS default) and language (or OS detection).
        _theme.Initialize();

        var lang = _store.LoadLanguage();
        if (string.IsNullOrEmpty(lang))
            lang = LocalizationManager.ResolveOsLanguage(CultureInfo.CurrentUICulture);
        LocalizationManager.Instance.SetLanguage(lang);
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new AppShell());
}
