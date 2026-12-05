using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class SettingsViewModel : PageViewModelBase
{
    public override string Title => "Settings";

    public string[] DataSources { get; } = { "Live feed", "Local snapshot" };
    public string[] Ranges { get; } = { "Aggressive", "Balanced", "Conservative" };
    public int[] PollOptions { get; } = { 3, 5, 6, 10, 15, 30, 60 };
    public double[] CeilingOptions { get; } = { 1.05, 1.10, 1.15, 1.20, 1.30, 1.50 };

    [ObservableProperty] private string _dataSource = "Live feed";
    [ObservableProperty] private string _apiEndpoint = "https://blue-api.morpho.org/graphql";
    [ObservableProperty] private string _rpcEndpoint = "https://mainnet.base.org";
    [ObservableProperty] private int _pollIntervalSeconds = 6;
    [ObservableProperty] private double _healthFactorCeiling = 1.15;
    [ObservableProperty] private string _strategy = "Balanced";
    [ObservableProperty] private bool _autoLiquidate = true;
    [ObservableProperty] private bool _notifyOnFill = true;
    [ObservableProperty] private bool _notifyOnCandidate = true;
    [ObservableProperty] private bool _realExecution;

    // Feed diagnostics: exercise the empty / error response paths across pages.
    [ObservableProperty] private bool _forceEmptyFeed;
    [ObservableProperty] private bool _forceFeedError;

    public SettingsViewModel(IMarketDataService data, ToastService toasts) : base(data, toasts)
    {
        // settings page itself never shows empty/error chrome
    }

    public override Task LoadAsync(bool silent = false) => Task.CompletedTask;

    partial void OnForceEmptyFeedChanged(bool value)
    {
        if (value) ForceFeedError = false;
        ApplyFeedState();
    }

    partial void OnForceFeedErrorChanged(bool value)
    {
        if (value) ForceEmptyFeed = false;
        ApplyFeedState();
    }

    partial void OnRealExecutionChanged(bool value)
    {
        if (value)
        {
            RealExecution = false;
            Toasts.Show("On-chain execution is not enabled in this build.", ToastKind.Warning, "Unavailable");
        }
    }

    private void ApplyFeedState()
    {
        Data.State = ForceFeedError ? FeedState.Error
                   : ForceEmptyFeed ? FeedState.Empty
                   : FeedState.Normal;
    }

    [RelayCommand]
    private void Save()
    {
        Toasts.Show($"Saved · poll {PollIntervalSeconds}s · HF ceiling {HealthFactorCeiling:0.00}",
            ToastKind.Success, "Settings");
    }

    [RelayCommand]
    private void Reset()
    {
        DataSource = "Live feed";
        ApiEndpoint = "https://blue-api.morpho.org/graphql";
        RpcEndpoint = "https://mainnet.base.org";
        PollIntervalSeconds = 6;
        HealthFactorCeiling = 1.15;
        Strategy = "Balanced";
        AutoLiquidate = true;
        NotifyOnFill = true;
        NotifyOnCandidate = true;
        ForceEmptyFeed = false;
        ForceFeedError = false;
        Toasts.Show("Settings reset to defaults", ToastKind.Info);
    }
}
