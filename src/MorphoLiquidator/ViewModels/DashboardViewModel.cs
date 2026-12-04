using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class DashboardViewModel : PageViewModelBase
{
    public override string Title => "Dashboard";

    public ObservableCollection<StatItem> Stats { get; } = new();
    public ObservableCollection<PositionItem> Candidates { get; } = new();
    public ObservableCollection<ActivityItem> RecentActivity { get; } = new();
    public ObservableCollection<MarketItem> TopMarkets { get; } = new();

    [ObservableProperty] private int _healthyCount;
    [ObservableProperty] private int _atRiskCount;
    [ObservableProperty] private int _liquidatableCount;
    [ObservableProperty] private double _totalMonitoredUsd;
    [ObservableProperty] private double _healthyRatio;
    [ObservableProperty] private double _atRiskRatio;
    [ObservableProperty] private double _liquidatableRatio;

    public DashboardViewModel(IMarketDataService data, ToastService toasts) : base(data, toasts) { }

    public override async Task LoadAsync(bool silent = false)
    {
        await RunLoad(async () =>
        {
            var positions = await Data.GetPositionsAsync();
            var markets = await Data.GetMarketsAsync();

            if (!silent)
            {
                var stats = await Data.GetStatsAsync();
                var activity = await Data.GetActivityAsync();
                Stats.Replace(stats);
                RecentActivity.Replace(activity.Take(6));
                TopMarkets.Replace(markets.OrderByDescending(m => m.TotalSupplyUsd).Take(4));
                Candidates.Replace(positions.Where(p => p.HealthFactor < 1.2).OrderBy(p => p.HealthFactor).Take(6));
            }

            HealthyCount = positions.Count(p => p.Status == PositionStatus.Healthy);
            AtRiskCount = positions.Count(p => p.Status == PositionStatus.AtRisk);
            LiquidatableCount = positions.Count(p => p.Status == PositionStatus.Liquidatable);
            TotalMonitoredUsd = positions.Sum(p => p.CollateralUsd);

            var total = Math.Max(1, HealthyCount + AtRiskCount + LiquidatableCount);
            HealthyRatio = (double)HealthyCount / total;
            AtRiskRatio = (double)AtRiskCount / total;
            LiquidatableRatio = (double)LiquidatableCount / total;

            IsEmpty = silent ? positions.Count == 0 : Stats.Count == 0 && positions.Count == 0;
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
            if (result.Success)
            {
                Toasts.Show(result.Message, ToastKind.Success, "Liquidation filled");
                await LoadAsync();
            }
            else
            {
                Toasts.Show(result.Message, ToastKind.Warning);
            }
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

internal static class CollectionExtensions
{
    public static void Replace<T>(this ObservableCollection<T> col, IEnumerable<T> items)
    {
        col.Clear();
        foreach (var i in items) col.Add(i);
    }
}
