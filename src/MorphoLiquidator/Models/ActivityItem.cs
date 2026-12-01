namespace MorphoLiquidator.Models;

/// A liquidation fill / activity event.
public class ActivityItem
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string Market { get; init; } = "WETH / USDC";
    public string User { get; init; } = "0x0000…0000";
    public double RepaidUsd { get; init; }
    public double SeizedUsd { get; init; }
    public double ProfitUsd { get; init; }
    public FillStatus Status { get; init; } = FillStatus.Filled;

    public string ShortUser => User.Length > 12 ? User[..6] + "…" + User[^4..] : User;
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
