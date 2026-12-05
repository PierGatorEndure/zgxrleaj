namespace MorphoLiquidator.Models;

public class LogEntry
{
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public LogLevel Level { get; init; } = LogLevel.Info;
    public string Source { get; init; } = "app";
    public string Message { get; init; } = "";

    public string Time => Timestamp.ToString("HH:mm:ss");
    public string LevelTag => Level.ToString().ToUpperInvariant();
}

public class FeedHealth
{
    public int ApiLatencyMs { get; init; }
    public int RpcLatencyMs { get; init; }
    public string BlockHead { get; init; } = "";
    public string Uptime { get; init; } = "";
    public string LastSync { get; init; } = "";
    public int TrackedMarkets { get; init; }
    public int TrackedPositions { get; init; }
}
