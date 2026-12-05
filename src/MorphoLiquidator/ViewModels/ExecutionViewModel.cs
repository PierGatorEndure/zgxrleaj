using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

public partial class ExecutionViewModel : PageViewModelBase
{
    private readonly IWalletService _wallet;

    public override string Title => "Execution";

    public WalletInfo Wallet => _wallet.Wallet;
    public ObservableCollection<TxRecord> Txs { get; } = new();

    public string[] GasProfiles { get; } = { "Standard", "Fast", "Instant" };
    public string[] SlippageOptions { get; } = { "0.5%", "1.0%", "2.0%" };

    [ObservableProperty] private string _gasProfile = "Fast";
    [ObservableProperty] private string _slippage = "1.0%";
    [ObservableProperty] private bool _isConnecting;
    [ObservableProperty] private bool _onChainExecution;

    public ExecutionViewModel(IMarketDataService data, ToastService toasts, IWalletService wallet)
        : base(data, toasts)
    {
        _wallet = wallet;
    }

    public override async Task LoadAsync(bool silent = false)
    {
        await RunLoad(async () =>
        {
            var txs = await _wallet.GetTransactionsAsync();
            if (!silent)
            {
                Txs.Replace(txs);
                IsEmpty = false; // page is meaningful even with no wallet
            }
        }, silent);
    }

    [RelayCommand]
    private async Task ConnectAsync()
    {
        if (IsConnecting || Wallet.IsConnected) return;
        IsConnecting = true;
        try
        {
            await _wallet.ConnectAsync();
            Toasts.Show(Wallet.ShortAddress + " on Base", ToastKind.Success, "Wallet connected");
            await LoadAsync();
        }
        finally
        {
            IsConnecting = false;
        }
    }

    [RelayCommand]
    private void Disconnect()
    {
        _wallet.Disconnect();
        Txs.Clear();
        OnChainExecution = false;
        Toasts.Show("Wallet disconnected", ToastKind.Info);
    }

    [RelayCommand]
    private void CopyAddress()
    {
        if (string.IsNullOrEmpty(Wallet.Address)) return;
        try { Clipboard.SetText(Wallet.Address); Toasts.Show("Address copied", ToastKind.Info); }
        catch (Exception ex) { Toasts.Show("Clipboard unavailable: " + ex.Message, ToastKind.Warning); }
    }

    partial void OnOnChainExecutionChanged(bool value)
    {
        if (!value) return;
        // bounce back: guard both preconditions
        OnChainExecution = false;
        if (!Wallet.IsConnected)
            Toasts.Show("Connect a wallet before enabling execution.", ToastKind.Warning, "Wallet required");
        else
            Toasts.Show("Execution module is not activated yet.", ToastKind.Warning, "Unavailable");
    }
}
