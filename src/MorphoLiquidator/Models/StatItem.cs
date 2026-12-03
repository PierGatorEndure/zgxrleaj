namespace MorphoLiquidator.Models;

/// Small stat/metric tile shown on the dashboard.
public class StatItem
{
    public string Label { get; init; } = "";
    public string Value { get; init; } = "";
    public string Delta { get; init; } = "";
    public bool DeltaPositive { get; init; } = true;
    public string IconGlyph { get; init; } = "";
    public string Accent { get; init; } = "#4F7CFF";
    public double[] Sparkline { get; init; } = Array.Empty<double>();
}

/// A single point in a chart series.
public class AnalyticsPoint
{
    public string Label { get; init; } = "";
    public double Value { get; init; }
    /// Value normalized against the series max (0..1), for bar heights.
    public double Ratio { get; set; }
}
