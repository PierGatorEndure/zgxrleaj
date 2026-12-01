namespace MorphoLiquidator.Services;

/// Raised by the data feed when it cannot return a snapshot.
public class DataFeedException : Exception
{
    public DataFeedException(string message) : base(message) { }
    public DataFeedException(string message, Exception inner) : base(message, inner) { }
}

/// Outcome of a liquidation attempt.
public record LiquidationResult(bool Success, double RepaidUsd, double SeizedUsd, double ProfitUsd, string Message);
