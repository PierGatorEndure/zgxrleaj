using CommunityToolkit.Mvvm.ComponentModel;

namespace MorphoLiquidator.Models;

/// One borrow position as shown in the table / candidate panels.
public partial class PositionItem : ObservableObject
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShortUser))]
    private string _user = "0x0000000000000000000000000000000000000000";

    [ObservableProperty]
    private string _market = "WETH / USDC";

    [ObservableProperty]
    private string _collateralSymbol = "WETH";

    [ObservableProperty]
    private double _collateralUsd;

    [ObservableProperty]
    private string _borrowSymbol = "USDC";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MaxBorrowUsd))]
    [NotifyPropertyChangedFor(nameof(LiquidationMarginUsd))]
    private double _borrowUsd;

    [ObservableProperty]
    private double _lltv;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    [NotifyPropertyChangedFor(nameof(MaxBorrowUsd))]
    [NotifyPropertyChangedFor(nameof(HealthPercent))]
    [NotifyPropertyChangedFor(nameof(LiquidationMarginUsd))]
    private double _healthFactor;

    [ObservableProperty]
    private double[] _trend = Array.Empty<double>();

    /// True while a liquidation for this row is in flight (drives row spinner).
    [ObservableProperty]
    private bool _isActing;

    public string ShortUser => User.Length > 12 ? User[..6] + "…" + User[^4..] : User;

    public PositionStatus Status =>
        HealthFactor < 1.0 ? PositionStatus.Liquidatable :
        HealthFactor < 1.15 ? PositionStatus.AtRisk :
        PositionStatus.Healthy;

    public double MaxBorrowUsd => BorrowUsd * HealthFactor;

    /// 0..1 clamp of health for the bar visual (maps HF 0.8..1.6 -> 0..1).
    public double HealthPercent => Math.Clamp((HealthFactor - 0.8) / 0.8, 0.02, 1);

    /// How much room (in USD) before this position becomes liquidatable.
    public double LiquidationMarginUsd => Math.Max(0, MaxBorrowUsd - BorrowUsd);

    public double IncentiveFactor => Lltv >= 0.86 ? 1.15 : 1.15 / (1 - 0.3 * Lltv);
}
