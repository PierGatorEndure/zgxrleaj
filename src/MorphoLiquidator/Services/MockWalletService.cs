using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

/// Stand-in wallet until the execution module (keys, signing, broadcast) lands.
public sealed class MockWalletService : IWalletService
{
    private readonly Random _rng = new(31337);
    private readonly List<TxRecord> _txs = new();

    public WalletInfo Wallet { get; } = new();

    public async Task<bool> ConnectAsync(CancellationToken ct = default)
    {
        await Task.Delay(1300, ct); // handshake with the provider
        Wallet.Address = RandomAddress();
        Wallet.EthBalance = Math.Round(1.2 + _rng.NextDouble() * 3.4, 4);
        Wallet.UsdcBalance = Math.Round(18_000 + _rng.NextDouble() * 40_000, 2);
        Wallet.IsConnected = true;
        SeedTxs();
        return true;
    }

    public void Disconnect()
    {
        Wallet.IsConnected = false;
        Wallet.Address = "";
        Wallet.EthBalance = 0;
        Wallet.UsdcBalance = 0;
        _txs.Clear();
    }

    public async Task<IReadOnlyList<TxRecord>> GetTransactionsAsync(CancellationToken ct = default)
    {
        await Task.Delay(_rng.Next(120, 300), ct);
        return _txs.ToList();
    }

    private void SeedTxs()
    {
        if (_txs.Count > 0) return;
        string[] methods = { "liquidate", "liquidate", "repay", "supplyCollateral" };
        for (var i = 0; i < 5; i++)
        {
            _txs.Add(new TxRecord
            {
                Hash = "0x" + Convert.ToHexString(RandomBytes(32)).ToLowerInvariant(),
                Method = methods[_rng.Next(methods.Length)],
                Timestamp = DateTime.Now.AddMinutes(-_rng.Next(4, 400)),
                Status = i == 2 ? "reverted" : "confirmed",
                GasUsd = Math.Round(0.4 + _rng.NextDouble() * 2.2, 2),
                ValueUsd = Math.Round(2_000 + _rng.NextDouble() * 30_000, 2)
            });
        }
        _txs.Sort((a, b) => b.Timestamp.CompareTo(a.Timestamp));
    }

    private string RandomAddress()
    {
        const string hex = "0123456789abcdef";
        var chars = new char[40];
        for (var i = 0; i < 40; i++) chars[i] = hex[_rng.Next(16)];
        return "0x" + new string(chars);
    }

    private byte[] RandomBytes(int n)
    {
        var b = new byte[n];
        _rng.NextBytes(b);
        return b;
    }
}
