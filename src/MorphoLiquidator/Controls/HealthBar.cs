using System.Windows;
using System.Windows.Media;

namespace MorphoLiquidator.Controls;

/// Rounded health bar. Percent is 0..1; Fill sets the bar color (status-driven).
public class HealthBar : FrameworkElement
{
    public static readonly DependencyProperty PercentProperty = DependencyProperty.Register(
        nameof(Percent), typeof(double), typeof(HealthBar),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(HealthBar),
        new FrameworkPropertyMetadata(Brushes.LimeGreen, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TrackProperty = DependencyProperty.Register(
        nameof(Track), typeof(Brush), typeof(HealthBar),
        new FrameworkPropertyMetadata(new SolidColorBrush(Color.FromRgb(0x1B, 0x22, 0x30)),
            FrameworkPropertyMetadataOptions.AffectsRender));

    public double Percent { get => (double)GetValue(PercentProperty); set => SetValue(PercentProperty, value); }
    public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush Track { get => (Brush)GetValue(TrackProperty); set => SetValue(TrackProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var w = RenderSize.Width;
        var h = RenderSize.Height;
        if (w <= 0 || h <= 0) return;
        var r = h / 2;

        dc.DrawRoundedRectangle(Track, null, new Rect(0, 0, w, h), r, r);

        var pct = Math.Clamp(Percent, 0, 1);
        var fw = Math.Max(h, w * pct); // keep at least a rounded cap visible
        dc.DrawRoundedRectangle(Fill, null, new Rect(0, 0, fw, h), r, r);

        // subtle marker at the "1.0" (liquidation) point
        var markerX = w * 0.625; // 1.0 sits ~62.5% along our 0.8..1.6 mapping
        if (markerX > 2 && markerX < w - 2)
        {
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), 1);
            pen.Freeze();
            dc.DrawLine(pen, new Point(markerX, 1), new Point(markerX, h - 1));
        }
    }
}
