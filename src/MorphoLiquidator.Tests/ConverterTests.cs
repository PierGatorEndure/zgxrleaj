using System.Globalization;
using System.Windows;
using System.Windows.Media;
using MorphoLiquidator.Converters;
using MorphoLiquidator.Models;

namespace MorphoLiquidator.Tests;

public class ConverterTests
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;

    [Fact]
    public void StatusToText_maps_all_states()
    {
        var c = new StatusToText();
        Assert.Equal("Liquidatable", c.Convert(PositionStatus.Liquidatable, typeof(string), null!, C));
        Assert.Equal("At risk", c.Convert(PositionStatus.AtRisk, typeof(string), null!, C));
        Assert.Equal("Healthy", c.Convert(PositionStatus.Healthy, typeof(string), null!, C));
    }

    [Theory]
    [InlineData(1234.5, null, "$1,234.50")]
    [InlineData(42_500_000, "compact", "$42.50M")]
    [InlineData(12_480, "compact", "$12.5K")]
    [InlineData(950, "compact", "$950.00")]
    public void UsdFormat_renders(double value, string? param, string expected)
    {
        var c = new UsdFormat();
        Assert.Equal(expected, c.Convert(value, typeof(string), param!, C));
    }

    [Theory]
    [InlineData(123.4, "+$123.40")]
    [InlineData(-5, "-$5.00")]
    [InlineData(0, "+$0.00")]
    public void SignedUsd_prefixes_sign(double value, string expected)
    {
        Assert.Equal(expected, new SignedUsd().Convert(value, typeof(string), null!, C));
    }

    [Fact]
    public void PercentFormat_scales_by_100()
    {
        Assert.Equal("86.0%", new PercentFormat().Convert(0.86, typeof(string), null!, C));
    }

    [Fact]
    public void BoolToVisibility_supports_inverse()
    {
        var c = new BoolToVisibility();
        Assert.Equal(Visibility.Visible, c.Convert(true, typeof(Visibility), null!, C));
        Assert.Equal(Visibility.Collapsed, c.Convert(true, typeof(Visibility), "Inverse", C));
    }

    [Fact]
    public void EmptyToVisibility_counts_collections()
    {
        var c = new EmptyToVisibility();
        Assert.Equal(Visibility.Visible, c.Convert(0, typeof(Visibility), null!, C));
        Assert.Equal(Visibility.Collapsed, c.Convert(3, typeof(Visibility), null!, C));
        Assert.Equal(Visibility.Collapsed, c.Convert("", typeof(Visibility), "Inverse", C));
    }

    [Fact]
    public void RatioToGridLength_produces_star()
    {
        var gl = (GridLength)new RatioToGridLength().Convert(0.5, typeof(GridLength), null!, C);
        Assert.Equal(GridUnitType.Star, gl.GridUnitType);
        Assert.Equal(0.5, gl.Value, 6);
    }

    [Fact]
    public void RatioToHeight_uses_parameter_as_max()
    {
        var h = (double)new RatioToHeight().Convert(0.5, typeof(double), "150", C);
        Assert.Equal(75, h, 6);
    }

    [Fact]
    public void StringToBrush_falls_back_on_garbage()
    {
        var b = (SolidColorBrush)new StringToBrush().Convert("not-a-color", typeof(Brush), null!, C);
        Assert.Equal(Color.FromRgb(0x4F, 0x7C, 0xFF), b.Color);
    }

    [Fact]
    public void SeverityGlyphs_differ_per_level()
    {
        var c = new SeverityToGlyph();
        var crit = (string)c.Convert(AlertSeverity.Critical, typeof(string), null!, C);
        var info = (string)c.Convert(AlertSeverity.Info, typeof(string), null!, C);
        Assert.NotEqual(crit, info);
    }
}
