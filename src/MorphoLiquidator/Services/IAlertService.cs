using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

public interface IAlertService
{
    int UnreadCount { get; }
    event Action? AlertsChanged;
    Task<IReadOnlyList<AlertItem>> GetAlertsAsync(CancellationToken ct = default);
    void MarkAllRead();
    void Clear();
}
