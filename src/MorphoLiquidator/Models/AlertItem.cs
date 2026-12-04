using CommunityToolkit.Mvvm.ComponentModel;

namespace MorphoLiquidator.Models;

public partial class AlertItem : ObservableObject
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public string Market { get; init; } = "";
    public AlertSeverity Severity { get; init; } = AlertSeverity.Info;

    [ObservableProperty] private bool _isRead;

    public string TimeAgo
    {
        get
        {
            var span = DateTime.Now - Timestamp;
            if (span.TotalSeconds < 60) return $"{(int)span.TotalSeconds}s ago";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
            return $"{(int)span.TotalDays}d ago";
        }
    }
}
