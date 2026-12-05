using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

public interface IWalletService
{
    WalletInfo Wallet { get; }
    Task<bool> ConnectAsync(CancellationToken ct = default);
    void Disconnect();
    Task<IReadOnlyList<TxRecord>> GetTransactionsAsync(CancellationToken ct = default);
}
