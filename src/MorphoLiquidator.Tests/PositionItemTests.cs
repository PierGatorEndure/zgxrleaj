using MorphoLiquidator.Models;

namespace MorphoLiquidator.Tests;

public class PositionItemTests
{
    [Theory]
    [InlineData(0.85, PositionStatus.Liquidatable)]
    [InlineData(0.999, PositionStatus.Liquidatable)]
    [InlineData(1.0, PositionStatus.AtRisk)]
    [InlineData(1.14, PositionStatus.AtRisk)]
    [InlineData(1.15, PositionStatus.Healthy)]
    [InlineData(2.5, PositionStatus.Healthy)]
    public void Status_follows_health_factor_bands(double hf, PositionStatus expected)
    {
        var p = new PositionItem { HealthFactor = hf };
        Assert.Equal(expected, p.Status);
    }

    [Fact]
    public void MaxBorrow_is_debt_times_hf()
    {
        var p = new PositionItem { BorrowUsd = 10_000, HealthFactor = 1.2 };
        Assert.Equal(12_000, p.MaxBorrowUsd, 6);
    }

    [Fact]
    public void HealthPercent_clamps_to_bar_window()
    {
        Assert.Equal(0.02, new PositionItem { HealthFactor = 0.5 }.HealthPercent, 6);
        Assert.Equal(1.0, new PositionItem { HealthFactor = 3.0 }.HealthPercent, 6);
        Assert.Equal(0.25, new PositionItem { HealthFactor = 1.0 }.HealthPercent, 6);
    }

    [Theory]
    [InlineData(0.86, 1.15)]     // cap branch kicks in at HIGH_LLTV
    [InlineData(0.945, 1.15)]
    [InlineData(0.77, 1.4954)]   // 1.15 / (1 - 0.3*0.77)
    [InlineData(0.5, 1.3529)]    // 1.15 / 0.85
    public void IncentiveFactor_matches_morpho_curve(double lltv, double expected)
    {
        var p = new PositionItem { Lltv = lltv };
        Assert.Equal(expected, p.IncentiveFactor, 3);
    }

    [Fact]
    public void LiquidationMargin_zero_when_underwater()
    {
        var p = new PositionItem { BorrowUsd = 10_000, HealthFactor = 0.95 };
        Assert.Equal(0, p.LiquidationMarginUsd);
    }
}
