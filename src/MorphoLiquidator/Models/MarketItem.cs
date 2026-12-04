using CommunityToolkit.Mvvm.ComponentModel;

namespace MorphoLiquidator.Models;

/// A Morpho market row.
public partial class MarketItem : ObservableObject
{
    public string UniqueKey { get; init; } = "0x" + Guid.NewGuid().ToString("N");

    [ObservableProperty]
    private string _collateralSymbol = "WETH";

    [ObservableProperty]
    private string _loanSymbol = "USDC";

    [ObservableProperty]
    private double _lltv;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Utilization))]
    private double _totalSupplyUsd;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Utilization))]
    private double _totalBorrowUsd;

    [ObservableProperty]
    private double _supplyApy;

    [ObservableProperty]
    private double _borrowApy;

    [ObservableProperty]
    private double _liquidityUsd;

    [ObservableProperty]
    private string _accent = "#4F7CFF";

    public string Pair => CollateralSymbol + " / " + LoanSymbol;

    public double Utilization => TotalSupplyUsd <= 0 ? 0 : Math.Clamp(TotalBorrowUsd / TotalSupplyUsd, 0, 1);
}
