using System.Collections.ObjectModel;
using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

public interface ISystemLog
{
    /// Live, newest-last. Mutated on the UI thread.
    ObservableCollection<LogEntry> Entries { get; }
    bool Paused { get; set; }
    Task<FeedHealth> GetHealthAsync(CancellationToken ct = default);
    void Clear();
}
