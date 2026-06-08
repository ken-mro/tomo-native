using System.Globalization;

namespace Tomo.Services.Localization;

/// <summary>
/// XAML markup: <c>Text="{loc:Translate Mode_Work}"</c>. Binds to the shared
/// <see cref="LocalizationManager"/> indexer so text follows runtime language changes.
/// </summary>
[ContentProperty(nameof(Key))]
public sealed class TranslateExtension : IMarkupExtension<BindingBase>
{
    public string Key { get; set; } = "";

    public BindingBase ProvideValue(IServiceProvider serviceProvider) => new Binding
    {
        Mode = BindingMode.OneWay,
        Path = $"[{Key}]",
        Source = LocalizationManager.Instance,
    };

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) =>
        ProvideValue(serviceProvider);
}
