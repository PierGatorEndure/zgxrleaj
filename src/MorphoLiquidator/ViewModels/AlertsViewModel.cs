using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class AlertsViewModel : PageViewModelBase
{
    private readonly IAlertService _alerts;
    private List<AlertItem> _all = new();

    public override string Title => "Alerts";

    public ObservableCollection<AlertItem> Items { get; } = new();
    public string[] SeverityFilters { get; } = { "All", "Critical", "Warning", "Info" };

    [ObservableProperty] private string _severityFilter = "All";
    [ObservableProperty] private int _criticalCount;
    [ObservableProperty] private int _totalCount;

    public AlertsViewModel(IMarketDataService data, ToastService toasts, IAlertService alerts)
        : base(data, toasts)
    {
        _alerts = alerts;
    }

    public override async Task LoadAsync(bool silent = false)
    {
        await RunLoad(async () =>
        {
            var list = await _alerts.GetAlertsAsync();
            if (!silent)
            {
                _all = list.ToList();
                _alerts.MarkAllRead(); // opening the page reads everything
                ApplyFilter();
                IsEmpty = Items.Count == 0;
            }
            else
            {
                IsEmpty = list.Count == 0;
            }

            CriticalCount = _all.Count(a => a.Severity == AlertSeverity.Critical);
            TotalCount = _all.Count;
        }, silent);
    }

    partial void OnSeverityFilterChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        IEnumerable<AlertItem> q = _all;
        if (SeverityFilter != "All" && Enum.TryParse<AlertSeverity>(SeverityFilter, out var sev))
            q = q.Where(a => a.Severity == sev);
        Items.Replace(q.OrderByDescending(a => a.Timestamp));
        IsEmpty = Items.Count == 0;
    }

    [RelayCommand]
    private async Task ClearAllAsync()
    {
        _alerts.Clear();
        await LoadAsync();
        Toasts.Show("Alert history cleared", ToastKind.Info);
    }
}
