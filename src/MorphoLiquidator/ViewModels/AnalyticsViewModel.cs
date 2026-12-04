using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class AnalyticsViewModel : PageViewModelBase
{
    public override string Title => "Analytics";

    public ObservableCollection<AnalyticsPoint> ProfitSeries { get; } = new();
    public ObservableCollection<AnalyticsPoint> LiquidationsByMarket { get; } = new();

    [ObservableProperty] private double _cumulativeProfit;
    [ObservableProperty] private double _bestDay;
    [ObservableProperty] private double _avgPerDay;
    [ObservableProperty] private int _totalFills;
    [ObservableProperty] private string _range = "14D";
    [ObservableProperty] private double[] _profitValues = Array.Empty<double>();
    public string[] Ranges { get; } = { "7D", "14D", "30D" };

    public AnalyticsViewModel(IMarketDataService data, ToastService toasts) : base(data, toasts) { }

    public override async Task LoadAsync(bool silent = false)
    {
        // charts are redrawn wholesale; skip background refresh so they sit still
        if (silent) return;

        await RunLoad(async () =>
        {
            var profit = await Data.GetProfitSeriesAsync();
            var byMarket = await Data.GetLiquidationsByMarketAsync();

            ProfitValues = profit.Select(p => p.Value).ToArray();
            ProfitSeries.Replace(profit);

            var maxLiq = byMarket.Count == 0 ? 1 : byMarket.Max(b => b.Value);
            foreach (var b in byMarket) b.Ratio = b.Value / maxLiq;
            LiquidationsByMarket.Replace(byMarket);

            CumulativeProfit = profit.Sum(p => p.Value);
            BestDay = profit.Count == 0 ? 0 : profit.Max(p => p.Value);
            AvgPerDay = profit.Count == 0 ? 0 : CumulativeProfit / profit.Count;
            TotalFills = (int)byMarket.Sum(b => b.Value);

            IsEmpty = profit.Count == 0 && byMarket.Count == 0;
        });
    }

    partial void OnRangeChanged(string value)
    {
        // range switch just re-pulls the series in this build
        _ = LoadAsync();
    }
}
