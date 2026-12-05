using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IMarketDataService _data;
    private readonly IAlertService _alerts;
    private readonly ToastService _toasts;
    private readonly DispatcherTimer _refreshTimer;
    private readonly Dictionary<PageKey, PageViewModelBase> _pages = new();
    private readonly HashSet<PageKey> _loaded = new();

    public ToastService Toasts => _toasts;

    // sidebar groups
    public ObservableCollection<NavItemViewModel> MonitorNavItems { get; } = new()
    {
        new NavItemViewModel(PageKey.Dashboard, "Dashboard", "\uE80F"),
        new NavItemViewModel(PageKey.Positions, "Positions", "\uE8A9"),
        new NavItemViewModel(PageKey.Markets, "Markets", "\uE9D2"),
        new NavItemViewModel(PageKey.Activity, "Activity", "\uE9D5"),
        new NavItemViewModel(PageKey.Analytics, "Analytics", "\uE9F2"),
    };

    public ObservableCollection<NavItemViewModel> OpsNavItems { get; } = new()
    {
        new NavItemViewModel(PageKey.Alerts, "Alerts", "\uE7ED"),
        new NavItemViewModel(PageKey.Execution, "Execution", "\uE91C"),
    };

    public ObservableCollection<NavItemViewModel> SystemNavItems { get; } = new()
    {
        new NavItemViewModel(PageKey.System, "System", "\uEA18"),
        new NavItemViewModel(PageKey.Settings, "Settings", "\uE713"),
    };

    private IEnumerable<NavItemViewModel> AllNavItems =>
        MonitorNavItems.Concat(OpsNavItems).Concat(SystemNavItems);

    [ObservableProperty] private object? _currentPage;
    [ObservableProperty] private string _currentTitle = "Dashboard";
    [ObservableProperty] private string _currentSubtitle = "Live overview of monitored positions";
    [ObservableProperty] private bool _isSidebarCollapsed;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _isSyncing;
    [ObservableProperty] private string _connectionState = "Connected";
    [ObservableProperty] private string _lastUpdated = "—";
    [ObservableProperty] private int _unreadNotifications;
    [ObservableProperty] private bool _autoRefresh = true;
    [ObservableProperty] private PageKey _selectedKey = PageKey.Dashboard;

    public MainViewModel(IMarketDataService data, ToastService toasts,
        IAlertService alerts, ISystemLog log, IWalletService wallet)
    {
        _data = data;
        _toasts = toasts;
        _alerts = alerts;

        _pages[PageKey.Dashboard] = new DashboardViewModel(data, toasts);
        _pages[PageKey.Positions] = new PositionsViewModel(data, toasts);
        _pages[PageKey.Markets] = new MarketsViewModel(data, toasts);
        _pages[PageKey.Activity] = new ActivityViewModel(data, toasts);
        _pages[PageKey.Analytics] = new AnalyticsViewModel(data, toasts);
        _pages[PageKey.Alerts] = new AlertsViewModel(data, toasts, alerts);
        _pages[PageKey.Execution] = new ExecutionViewModel(data, toasts, wallet);
        _pages[PageKey.System] = new SystemViewModel(data, toasts, log);
        _pages[PageKey.MarketDetail] = new MarketDetailViewModel(data, toasts);
        _pages[PageKey.Settings] = new SettingsViewModel(data, toasts);

        _alerts.AlertsChanged += SyncAlertBadge;
        SyncAlertBadge();

        // TODO: take the interval from settings once appsettings binding lands
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        _refreshTimer.Tick += async (_, _) => await TickAsync();
    }

    public async Task InitializeAsync()
    {
        Navigate(PageKey.Dashboard);   // triggers the first (overlay) load
        _refreshTimer.Start();
        await Task.CompletedTask;
    }

    [RelayCommand]
    private void Navigate(PageKey key)
    {
        SelectedKey = key;
        foreach (var n in AllNavItems) n.IsSelected = n.Key == key;
        CurrentPage = _pages[key];
        CurrentTitle = PageMeta.Title(key);
        CurrentSubtitle = PageMeta.Subtitle(key);
        if (key == PageKey.Positions && _pages[key] is PositionsViewModel pv) pv.ApplyExternalSearch(SearchText);
        _ = LoadPageAsync(key);
    }

    /// Open one market's drill-down. Nav highlight stays on Markets.
    [RelayCommand]
    private void OpenMarket(MarketItem? market)
    {
        if (market is null) return;
        var vm = (MarketDetailViewModel)_pages[PageKey.MarketDetail];
        vm.Market = market;

        SelectedKey = PageKey.MarketDetail;
        CurrentPage = vm;
        CurrentTitle = market.Pair;
        CurrentSubtitle = "Market overview · Base · LLTV " + market.Lltv.ToString("0.0%");
        _ = SafeLoadCurrent(silent: false);
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarCollapsed = !IsSidebarCollapsed;

    [RelayCommand]
    private async Task RefreshAllAsync()
    {
        _toasts.Show("Refreshing feed…", ToastKind.Info);
        await SafeLoadCurrent(silent: false);
    }

    [RelayCommand]
    private void DismissToast(ToastItem? toast)
    {
        if (toast is not null) _toasts.Dismiss(toast);
    }

    // first visit loads with the overlay; revisits refresh silently in place
    private async Task LoadPageAsync(PageKey key)
    {
        var first = _loaded.Add(key);
        await SafeLoadCurrent(silent: !first);
    }

    partial void OnSelectedKeyChanged(PageKey value)
    {
        if (value == PageKey.Positions && _pages[PageKey.Positions] is PositionsViewModel p)
            p.ApplyExternalSearch(SearchText);
    }

    partial void OnSearchTextChanged(string value)
    {
        if (SelectedKey == PageKey.Positions && _pages[PageKey.Positions] is PositionsViewModel p)
            p.ApplyExternalSearch(value);
    }

    partial void OnAutoRefreshChanged(bool value)
    {
        if (value) _refreshTimer.Start();
        else _refreshTimer.Stop();
        ConnectionState = value ? "Connected" : "Paused";
    }

    private void SyncAlertBadge()
    {
        UnreadNotifications = _alerts.UnreadCount;
        foreach (var n in OpsNavItems)
            if (n.Key == PageKey.Alerts) n.Badge = _alerts.UnreadCount;
    }

    private async Task TickAsync()
    {
        if (!AutoRefresh) return;
        await SafeLoadCurrent(silent: true);
    }

    private async Task SafeLoadCurrent(bool silent)
    {
        if (CurrentPage is not PageViewModelBase vm) return;
        if (!silent)
        {
            IsSyncing = true;
            ConnectionState = "Syncing…";
        }
        try
        {
            await vm.LoadAsync(silent);
            ConnectionState = AutoRefresh ? "Connected" : "Paused";
            LastUpdated = DateTime.Now.ToString("HH:mm:ss");
        }
        catch
        {
            ConnectionState = "Feed error";
        }
        finally
        {
            IsSyncing = false;
        }
    }

    private static class PageMeta
    {
        public static string Title(PageKey k) => k switch
        {
            PageKey.Dashboard => "Dashboard",
            PageKey.Positions => "Positions",
            PageKey.Markets => "Markets",
            PageKey.Activity => "Activity",
            PageKey.Analytics => "Analytics",
            PageKey.Alerts => "Alerts",
            PageKey.Execution => "Execution",
            PageKey.System => "System",
            PageKey.MarketDetail => "Market",
            PageKey.Settings => "Settings",
            _ => ""
        };

        public static string Subtitle(PageKey k) => k switch
        {
            PageKey.Dashboard => "Live overview of monitored positions",
            PageKey.Positions => "Track health and act on liquidatable positions",
            PageKey.Markets => "Morpho Blue markets on Base",
            PageKey.Activity => "Recent liquidations and fills",
            PageKey.Analytics => "Performance and volume over time",
            PageKey.Alerts => "Candidate and execution alerts",
            PageKey.Execution => "Wallet, gas and transaction flow",
            PageKey.System => "Feed health and console output",
            PageKey.MarketDetail => "Market overview",
            PageKey.Settings => "Feed, thresholds and preferences",
            _ => ""
        };
    }
}
