using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class ActivityViewModel : PageViewModelBase
{
    public override string Title => "Activity";

    public ObservableCollection<ActivityItem> Items { get; } = new();
    public string[] StatusFilters { get; } = { "All", "Filled", "Pending", "Failed" };

    private List<ActivityItem> _all = new();

    [ObservableProperty] private string _statusFilter = "All";
    [ObservableProperty] private double _totalProfit;
    [ObservableProperty] private int _fillCount;
    [ObservableProperty] private double _bestFill;
    [ObservableProperty] private double _winRate;

    public ActivityViewModel(IMarketDataService data, ToastService toasts) : base(data, toasts) { }

    public override async Task LoadAsync(bool silent = false)
    {
        await RunLoad(async () =>
        {
            var list = await Data.GetActivityAsync();
            if (!silent)
            {
                _all = list.ToList();
                ApplyFilter();
                IsEmpty = Items.Count == 0;
            }
            else
            {
                IsEmpty = list.Count == 0;
            }

            var filled = _all.Where(a => a.Status == FillStatus.Filled).ToList();
            TotalProfit = filled.Sum(a => a.ProfitUsd);
            FillCount = filled.Count;
            BestFill = _all.Count == 0 ? 0 : _all.Max(a => a.ProfitUsd);
            WinRate = _all.Count == 0 ? 0 : (double)filled.Count / _all.Count;
        }, silent);
    }

    partial void OnStatusFilterChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        IEnumerable<ActivityItem> q = _all;
        if (StatusFilter != "All" && Enum.TryParse<FillStatus>(StatusFilter, out var fs))
            q = q.Where(a => a.Status == fs);
        Items.Replace(q.OrderByDescending(a => a.Timestamp));
        IsEmpty = Items.Count == 0;
    }

    [RelayCommand]
    private void ClearHistory()
    {
        Items.Clear();
        _all.Clear();
        TotalProfit = 0; FillCount = 0; BestFill = 0; WinRate = 0;
        IsEmpty = true;
        Toasts.Show("Activity log cleared", ToastKind.Info);
    }
}
