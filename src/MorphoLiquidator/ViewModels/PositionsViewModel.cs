using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class PositionsViewModel : PageViewModelBase
{
    public override string Title => "Positions";

    private List<PositionItem> _all = new();

    public ObservableCollection<PositionItem> Positions { get; } = new();
    public string[] StatusFilters { get; } = { "All", "Liquidatable", "At risk", "Healthy" };

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _statusFilter = "All";
    [ObservableProperty] private PositionItem? _selectedPosition;
    [ObservableProperty] private bool _isActingBulk;

    [ObservableProperty] private int _allCount;
    [ObservableProperty] private int _liquidatableCount;
    [ObservableProperty] private int _atRiskCount;
    [ObservableProperty] private int _healthyCount;

    public PositionsViewModel(IMarketDataService data, ToastService toasts) : base(data, toasts) { }

    public override async Task LoadAsync(bool silent = false)
    {
        await RunLoad(async () =>
        {
            var list = await Data.GetPositionsAsync();
            if (!silent)
            {
                _all = list.ToList();
                ApplyFilters();
                IsEmpty = Positions.Count == 0;
            }
            else
            {
                IsEmpty = list.Count == 0;
            }

            AllCount = _all.Count;
            LiquidatableCount = _all.Count(p => p.Status == PositionStatus.Liquidatable);
            AtRiskCount = _all.Count(p => p.Status == PositionStatus.AtRisk);
            HealthyCount = _all.Count(p => p.Status == PositionStatus.Healthy);
        }, silent);
    }

    public void ApplyExternalSearch(string text)
    {
        if (SearchText == text) return;
        SearchText = text;
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnStatusFilterChanged(string value) => ApplyFilters();

    private void ApplyFilters()
    {
        IEnumerable<PositionItem> q = _all;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var s = SearchText.Trim();
            q = q.Where(p =>
                p.Market.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.User.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.CollateralSymbol.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.BorrowSymbol.Contains(s, StringComparison.OrdinalIgnoreCase));
        }

        q = StatusFilter switch
        {
            "Liquidatable" => q.Where(p => p.Status == PositionStatus.Liquidatable),
            "At risk" => q.Where(p => p.Status == PositionStatus.AtRisk),
            "Healthy" => q.Where(p => p.Status == PositionStatus.Healthy),
            _ => q
        };

        // tried live re-sorting on every tick, rows kept jumping around while
        // you were reading them. order only changes on explicit reloads now
        Positions.Replace(q.OrderBy(p => p.HealthFactor));
        IsEmpty = Positions.Count == 0;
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

    [RelayCommand]
    private async Task LiquidateAllAsync()
    {
        var eligible = _all.Where(p => p.Status == PositionStatus.Liquidatable && !p.IsActing).ToList();
        if (eligible.Count == 0)
        {
            Toasts.Show("No liquidatable positions right now.", ToastKind.Info);
            return;
        }

        IsActingBulk = true;
        var total = 0d;
        var ok = 0;
        try
        {
            foreach (var p in eligible)
            {
                p.IsActing = true;
                try
                {
                    var r = await Data.LiquidateAsync(p);
                    if (r.Success) { total += r.ProfitUsd; ok++; }
                }
                finally { p.IsActing = false; }
            }
            Toasts.Show($"{ok} position(s) liquidated · +${total:N2}", ToastKind.Success, "Batch complete");
            await LoadAsync();
        }
        catch (DataFeedException ex)
        {
            Toasts.Show(ex.Message, ToastKind.Error);
        }
        finally
        {
            IsActingBulk = false;
        }
    }
}
