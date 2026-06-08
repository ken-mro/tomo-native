using System.ComponentModel;
using System.Globalization;

namespace Tomo.Services.Localization;

/// <summary>
/// Runtime-switchable string lookup. XAML binds to the <c>[key]</c> indexer via the
/// Translate markup; changing the language raises a change notification for the
/// indexer so every bound label updates live without an app restart — the same
/// behavior the web app gets from i18next. Replaces src/i18n.ts.
/// </summary>
public sealed class LocalizationManager : INotifyPropertyChanged
{
    public static LocalizationManager Instance { get; } = new();

    public static readonly string[] Supported = { "en", "ja", "zh", "es" };

    private IReadOnlyDictionary<string, string> _table = Strings.En;
    private string _language = "en";

    private LocalizationManager() { }

    public string Language => _language;

    public CultureInfo Culture => CultureInfo.GetCultureInfo(_language);

    public string this[string key] => _table.TryGetValue(key, out var v) ? v : key;

    /// <summary>Format a key's composite-format value with arguments.</summary>
    public string Format(string key, params object[] args) => string.Format(this[key], args);

    public void SetLanguage(string code)
    {
        if (!Supported.Contains(code)) code = "en";
        if (code == _language && Strings.Tables.ContainsKey(code)) return;
        _language = code;
        _table = Strings.Tables.TryGetValue(code, out var t) && t is not null ? t : Strings.En;
        // Refresh every binding sourced from this manager. We notify with an empty
        // property name (the "all properties changed" signal) rather than the indexer
        // name "Item[]" because MAUI does not reliably re-evaluate indexer bindings
        // ({loc:Translate ...}) on the "Item[]" notification — that left the subtitle
        // and parts of the Settings page stale until a second language switch. Only
        // {Translate} bindings are sourced from this object, so there's no reentrancy
        // risk (the Picker that once motivated the narrow signal is now buttons).
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    /// <summary>
    /// Pick the best supported language for an OS culture (e.g. "zh-Hans" → "zh").
    /// Ports the detection fallback in src/i18n.ts.
    /// </summary>
    public static string ResolveOsLanguage(CultureInfo culture)
    {
        var two = culture.TwoLetterISOLanguageName.ToLowerInvariant();
        return Supported.Contains(two) ? two : "en";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
