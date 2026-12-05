using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

/// Drill-down for one market: overview, price chart, its positions and fills.
public partial class MarketDetailViewModel : PageViewModelBase
{
    public override string Title => "Market";

    [ObservableProperty] private MarketItem? _market;
    [ObservableProperty] private double[] _priceSeries = Array.Empty<double>();
    [ObservableProperty] private int _positionCount;
    [ObservableProperty] private double _liquidatableDebtUsd;
    [ObservableProperty] private double _atRiskDebtUsd;

    public ObservableCollection<PositionItem> Positions { get; } = new();
    public ObservableCollection<ActivityItem> Fills { get; } = new();

    public MarketDetailViewModel(IMarketDataService data, ToastService toasts) : base(data, toasts) { }

    public override async Task LoadAsync(bool silent = false)
    {
        if (Market is null) return;
        var pair = Market.Pair;

        await RunLoad(async () =>
        {
            var prices = await Data.GetPriceSeriesAsync(Market.UniqueKey);
            var positions = (await Data.GetPositionsAsync())
                .Where(p => p.Market == pair)
                .OrderBy(p => p.HealthFactor)
                .ToList();
            var fills = (await Data.GetActivityAsync()).Where(a => a.Market == pair).Take(8).ToList();

            if (!silent)
            {
                PriceSeries = prices;
                Positions.Replace(positions);
                Fills.Replace(fills);
            }

            PositionCount = positions.Count;
            LiquidatableDebtUsd = positions.Where(p => p.Status == PositionStatus.Liquidatable).Sum(p => p.BorrowUsd);
            AtRiskDebtUsd = positions.Where(p => p.Status == PositionStatus.AtRisk).Sum(p => p.BorrowUsd);
            IsEmpty = false;
        }, silent);
    }

    [RelayCommand]
    private async Task LiquidateAsync(PositionItem? position)
    {
        if (position is null || position.IsActing) return;
        position.IsActing = true;
        try
        {
            var result = await Data.LiquidateAsync(position);
            Toasts.Show(result.Message, result.Success ? ToastKind.Success : ToastKind.Warning,
                result.Success ? "Liquidation filled" : "Not liquidatable");
            if (result.Success) await LoadAsync();
        }
        catch (DataFeedException ex)
        {
            Toasts.Show(ex.Message, ToastKind.Error);
        }
        finally
        {
            position.IsActing = false;
        }
    }
}
