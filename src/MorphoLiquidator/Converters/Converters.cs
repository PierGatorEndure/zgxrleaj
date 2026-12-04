using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using MorphoLiquidator.Models;

namespace MorphoLiquidator.Converters;

internal static class Palette
{
    public static readonly Brush Success = Freeze("#FF22C55E");
    public static readonly Brush SuccessSoft = Freeze("#2222C55E");
    public static readonly Brush Warning = Freeze("#FFF59E0B");
    public static readonly Brush WarningSoft = Freeze("#22F59E0B");
    public static readonly Brush Danger = Freeze("#FFEF4444");
    public static readonly Brush DangerSoft = Freeze("#22EF4444");
    public static readonly Brush Accent = Freeze("#FF4F7CFF");
    public static readonly Brush Muted = Freeze("#FF616E7C");

    private static Brush Freeze(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
}

public sealed class StatusToBrush : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        PositionStatus.Liquidatable => Palette.Danger,
        PositionStatus.AtRisk => Palette.Warning,
        _ => Palette.Success
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class StatusToSoftBrush : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        PositionStatus.Liquidatable => Palette.DangerSoft,
        PositionStatus.AtRisk => Palette.WarningSoft,
        _ => Palette.SuccessSoft
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class StatusToText : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        PositionStatus.Liquidatable => "Liquidatable",
        PositionStatus.AtRisk => "At risk",
        _ => "Healthy"
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class BoolToVisibility : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var flag = value is bool b && b;
        if (p is string s && s.Equals("Inverse", StringComparison.OrdinalIgnoreCase)) flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// Visible when the bound collection/count is zero (used for empty states).
public sealed class EmptyToVisibility : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var count = value switch
        {
            int i => i,
            System.Collections.ICollection col => col.Count,
            System.Collections.IEnumerable e => e.Cast<object>().Count(),
            _ => 0
        };
        var empty = count == 0;
        if (p is string s && s.Equals("Inverse", StringComparison.OrdinalIgnoreCase)) empty = !empty;
        return empty ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class StringToBrush : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        if (value is string hex && !string.IsNullOrEmpty(hex))
        {
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
            catch (Exception ex) when (ex is FormatException or InvalidOperationException)
            {
                // bad hex from the feed, fall through to the default accent
            }
        }
        return Palette.Accent;
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class UsdFormat : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var d = System.Convert.ToDouble(value);
        var abs = Math.Abs(d);
        var compact = p is string s && s == "compact";
        if (compact)
        {
            if (abs >= 1_000_000_000) return "$" + (d / 1_000_000_000).ToString("0.00") + "B";
            if (abs >= 1_000_000) return "$" + (d / 1_000_000).ToString("0.00") + "M";
            if (abs >= 1_000) return "$" + (d / 1_000).ToString("0.0") + "K";
        }
        return d.ToString("$#,0.00", CultureInfo.InvariantCulture);
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class PercentFormat : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        (System.Convert.ToDouble(value) * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class HfFormat : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        System.Convert.ToDouble(value).ToString("0.000", CultureInfo.InvariantCulture);
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class NumberFormat : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        System.Convert.ToDouble(value).ToString("N0", CultureInfo.InvariantCulture);
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class SignedUsd : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var d = System.Convert.ToDouble(value);
        return (d >= 0 ? "+$" : "-$") + Math.Abs(d).ToString("#,0.00", CultureInfo.InvariantCulture);
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class SignedToBrush : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        System.Convert.ToDouble(value) >= 0 ? Palette.Success : Palette.Danger;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class FillStatusToBrush : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        FillStatus.Filled => Palette.Success,
        FillStatus.Pending => Palette.Warning,
        _ => Palette.Danger
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class InverseBool : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => !(value is bool b && b);
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class BoolToDeltaBrush : IValueConverter{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is bool b && b ? Palette.Success : Palette.Danger;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class BoolToArrowGlyph : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is bool b && b ? "\uE74A" : "\uE74B"; // up : down
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class FillStatusToText : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        FillStatus.Filled => "Filled",
        FillStatus.Pending => "Pending",
        _ => "Failed"
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class SeverityToBrush : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        AlertSeverity.Critical => Palette.Danger,
        AlertSeverity.Warning => Palette.Warning,
        _ => Palette.Accent
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class SeverityToSoftBrush : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        AlertSeverity.Critical => Palette.DangerSoft,
        AlertSeverity.Warning => Palette.WarningSoft,
        _ => new SolidColorBrush(Color.FromArgb(0x22, 0x4F, 0x7C, 0xFF))
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class SeverityToGlyph : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        AlertSeverity.Critical => "\uE783",
        AlertSeverity.Warning => "\uE7BA",
        _ => "\uE946"
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class LogLevelToBrush : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        LogLevel.Error => Palette.Danger,
        LogLevel.Warn => Palette.Warning,
        LogLevel.Debug => Palette.Muted,
        _ => new SolidColorBrush(Color.FromRgb(0x7D, 0xA6, 0xFF))
    };
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// Multi-binding: percent (0..1) * available width -> pixel width for bar fills.
public sealed class PercentWidth : IMultiValueConverter
{
    public object Convert(object[] values, Type t, object p, CultureInfo c)
    {
        if (values.Length < 2) return 0d;
        var pct = System.Convert.ToDouble(values[0]);
        var width = System.Convert.ToDouble(values[1]);
        return Math.Max(0, pct * width);
    }
    public object[] ConvertBack(object value, Type[] t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// ratio (0..1) -> star GridLength, for proportional stacked bars.
public sealed class RatioToGridLength : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        new GridLength(Math.Max(0.0001, System.Convert.ToDouble(value)), GridUnitType.Star);
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// ratio (0..1) * parameter(max px) -> pixel height for bar charts.
public sealed class RatioToHeight : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var ratio = System.Convert.ToDouble(value);
        var max = double.TryParse(p as string, NumberStyles.Any, CultureInfo.InvariantCulture, out var m) ? m : 100;
        return Math.Max(2, ratio * max);
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}
