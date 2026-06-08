using System.Globalization;

namespace Tomo.Converters;

/// <summary>Maps a bool to one of two glyph strings (e.g. selected/unselected radio).</summary>
public sealed class BoolToGlyphConverter : IValueConverter
{
    public string TrueGlyph { get; set; } = "●";
    public string FalseGlyph { get; set; } = "○";

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? TrueGlyph : FalseGlyph;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
