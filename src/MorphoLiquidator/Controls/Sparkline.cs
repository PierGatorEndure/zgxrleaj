using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace MorphoLiquidator.Controls;

/// Lightweight area+line sparkline drawn from a double[] (no chart dependency).
public class Sparkline : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(object), typeof(Sparkline),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Sparkline),
        new FrameworkPropertyMetadata(Brushes.DodgerBlue, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty AreaOpacityProperty = DependencyProperty.Register(
        nameof(AreaOpacity), typeof(double), typeof(Sparkline),
        new FrameworkPropertyMetadata(0.18, FrameworkPropertyMetadataOptions.AffectsRender));

    // object (not double[]) so it can be bound inside compiled templates.
    public object? Values { get => GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public double AreaOpacity { get => (double)GetValue(AreaOpacityProperty); set => SetValue(AreaOpacityProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var vals = (Values as double[]) ?? (Values as IEnumerable<double>)?.ToArray();
        var w = RenderSize.Width;
        var h = RenderSize.Height;
        if (vals == null || vals.Length < 2 || w <= 1 || h <= 1) return;

        var min = vals.Min();
        var max = vals.Max();
        var range = Math.Max(1e-9, max - min);
        var pad = 2.0;

        Point At(int i)
        {
            var x = pad + (w - 2 * pad) * i / (vals.Length - 1);
            var y = pad + (h - 2 * pad) * (1 - (vals[i] - min) / range);
            return new Point(x, y);
        }

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(At(0), false, false);
            for (var i = 1; i < vals.Length; i++) ctx.LineTo(At(i), true, false);
        }
        geo.Freeze();

        // area fill under the line
        if (AreaOpacity > 0)
        {
            var last = At(vals.Length - 1);
            var first = At(0);
            var fillGeo = new StreamGeometry();
            using (var ctx = fillGeo.Open())
            {
                ctx.BeginFigure(new Point(first.X, h), true, true);
                for (var i = 0; i < vals.Length; i++) ctx.LineTo(At(i), true, false);
                ctx.LineTo(new Point(last.X, h), true, false);
            }
            fillGeo.Freeze();
            var fillBrush = Stroke.CloneCurrentValue();
            fillBrush.Opacity = AreaOpacity;
            fillBrush.Freeze();
            dc.DrawGeometry(fillBrush, null, fillGeo);
        }

        var pen = new Pen(Stroke, 1.8)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        pen.Freeze();
        dc.DrawGeometry(null, pen, geo);
    }
}
