using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class MarketsViewModel : PageViewModelBase
{
    public override string Title => "Markets";

    public ObservableCollection<MarketItem> Markets { get; } = new();

    [ObservableProperty] private MarketItem? _selectedMarket;
    [ObservableProperty] private string _searchText = string.Empty;

    private List<MarketItem> _all = new();

    public MarketsViewModel(IMarketDataService data, ToastService toasts) : base(data, toasts) { }

    public override async Task LoadAsync(bool silent = false)
    {
        await RunLoad(async () =>
        {
            var list = await Data.GetMarketsAsync();
            if (!silent)
            {
                _all = list.OrderByDescending(m => m.TotalSupplyUsd).ToList();
                SelectedMarket ??= _all.FirstOrDefault();
                ApplyFilter();
                IsEmpty = Markets.Count == 0;
            }
            else
            {
                IsEmpty = list.Count == 0;
            }
        }, silent);
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        IEnumerable<MarketItem> q = _all;
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var s = SearchText.Trim();
            q = q.Where(m => m.Pair.Contains(s, StringComparison.OrdinalIgnoreCase));
        }
        Markets.Replace(q);
        IsEmpty = Markets.Count == 0;
    }

    [RelayCommand]
    private void Select(MarketItem? m)
    {
        if (m is not null) SelectedMarket = m;
    }
}
