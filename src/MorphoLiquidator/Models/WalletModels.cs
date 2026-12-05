using CommunityToolkit.Mvvm.ComponentModel;

namespace MorphoLiquidator.Models;

public partial class WalletInfo : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShortAddress))]
    private string _address = "";

    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private double _ethBalance;
    [ObservableProperty] private double _usdcBalance;
    [ObservableProperty] private string _network = "Base";

    public string ShortAddress => Address.Length > 12 ? Address[..6] + "…" + Address[^4..] : "—";
}

public class TxRecord
{
    public string Hash { get; init; } = "";
    public string Method { get; init; } = "";
    public DateTime Timestamp { get; init; }
    public string Status { get; init; } = "confirmed";
    public double GasUsd { get; init; }
    public double ValueUsd { get; init; }

    public string ShortHash => Hash.Length > 14 ? Hash[..8] + "…" + Hash[^4..] : Hash;
    public string When => Timestamp.ToString("HH:mm:ss");
}
