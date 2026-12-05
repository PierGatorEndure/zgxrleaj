using System.Windows;
using MorphoLiquidator.Services;
using MorphoLiquidator.ViewModels;

namespace MorphoLiquidator;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        IMarketDataService data = new MockMarketDataService();
        var toasts = new ToastService();
        IAlertService alerts = new MockAlertService();
        ISystemLog log = new MockSystemLog();
        IWalletService wallet = new MockWalletService();
        var vm = new MainViewModel(data, toasts, alerts, log, wallet);

        var window = new MainWindow { DataContext = vm };
        MainWindow = window;
        window.Show();

        _ = vm.InitializeAsync();
    }
}
