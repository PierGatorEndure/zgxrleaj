using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class SystemViewModel : PageViewModelBase
{
    private readonly ISystemLog _log;

    public override string Title => "System";

    /// Filtered mirror of the live log, newest first.
    public ObservableCollection<LogEntry> Entries { get; } = new();
    public string[] LevelFilters { get; } = { "All", "Info", "Warn", "Error" };

    [ObservableProperty] private string _levelFilter = "All";
    [ObservableProperty] private bool _paused;

    [ObservableProperty] private int _apiLatencyMs;
    [ObservableProperty] private int _rpcLatencyMs;
    [ObservableProperty] private string _blockHead = "—";
    [ObservableProperty] private string _uptime = "—";
    [ObservableProperty] private string _lastSync = "—";
    [ObservableProperty] private int _trackedMarkets;
    [ObservableProperty] private int _trackedPositions;

    public SystemViewModel(IMarketDataService data, ToastService toasts, ISystemLog log)
        : base(data, toasts)
    {
        _log = log;
        _log.Entries.CollectionChanged += OnLogChanged;
        Rebuild();
    }

    public override async Task LoadAsync(bool silent = false)
    {
        await RunLoad(async () =>
        {
            var h = await _log.GetHealthAsync();
            ApiLatencyMs = h.ApiLatencyMs;
            RpcLatencyMs = h.RpcLatencyMs;
            BlockHead = h.BlockHead;
            Uptime = h.Uptime;
            LastSync = h.LastSync;
            TrackedMarkets = h.TrackedMarkets;
            TrackedPositions = h.TrackedPositions;
            IsEmpty = false;
        }, silent);
    }

    partial void OnLevelFilterChanged(string value) => Rebuild();

    partial void OnPausedChanged(bool value) => _log.Paused = value;

    private void OnLogChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewItems != null:
                foreach (LogEntry entry in e.NewItems)
                    if (Matches(entry)) Entries.Insert(0, entry);
                while (Entries.Count > 200) Entries.RemoveAt(Entries.Count - 1);
                break;
            case NotifyCollectionChangedAction.Remove when e.OldItems != null:
                foreach (LogEntry entry in e.OldItems) Entries.Remove(entry);
                break;
            case NotifyCollectionChangedAction.Reset:
                Entries.Clear();
                break;
            // Replace/Move: the log never does those; full rebuild is overkill
        }
    }

    private bool Matches(LogEntry e) =>
        LevelFilter == "All" || string.Equals(e.Level.ToString(), LevelFilter, StringComparison.OrdinalIgnoreCase);

    private void Rebuild()
    {
        Entries.Replace(_log.Entries.Where(Matches).Reverse());
    }

    [RelayCommand]
    private void ClearLog()
    {
        _log.Clear();
        Toasts.Show("Console cleared", ToastKind.Info);
    }
}
