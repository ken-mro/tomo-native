namespace Tomo.Views.Controls;

/// <summary>
/// Draws the timer's circular track and progress arc (the centered MM:SS + mode
/// label are overlaid as Labels). Ports TimerRing/ProgressRing from the web app:
/// the arc starts at 12 o'clock and sweeps clockwise as the interval elapses.
/// </summary>
public sealed class RingDrawable : IDrawable
{
    /// <summary>Fraction remaining, 0..1 (1 = full ring).</summary>
    public double Progress { get; set; } = 1;

    public Color Accent { get; set; } = Color.FromArgb("#f0564b");
    public Color Track { get; set; } = Color.FromArgb("#143a2a28");
    public float StrokeWidth { get; set; } = 14f;

    public void Draw(ICanvas canvas, RectF rect)
    {
        var inset = StrokeWidth / 2f + 1f;
        var box = new RectF(rect.X + inset, rect.Y + inset,
                            rect.Width - inset * 2, rect.Height - inset * 2);

        canvas.StrokeSize = StrokeWidth;
        canvas.StrokeLineCap = LineCap.Round;

        // Track (full circle).
        canvas.StrokeColor = Track;
        canvas.DrawEllipse(box);

        // Progress arc: start at top (90°), sweep clockwise by the remaining fraction.
        var p = Math.Clamp(Progress, 0, 1);
        if (p > 0)
        {
            canvas.StrokeColor = Accent;
            const float start = 90f;
            var end = start - 360f * (float)p;
            canvas.DrawArc(box.X, box.Y, box.Width, box.Height, start, end, clockwise: true, closed: false);
        }
    }
}
