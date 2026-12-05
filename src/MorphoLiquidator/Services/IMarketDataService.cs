using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

/// Supplies markets, positions, activity and analytics to the UI.
/// Implementations decide where the numbers come from.
public interface IMarketDataService
{
    /// Demo switch: Normal / Empty / Error. Driven from Settings.
    FeedState State { get; set; }

    Task<IReadOnlyList<MarketItem>> GetMarketsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PositionItem>> GetPositionsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ActivityItem>> GetActivityAsync(CancellationToken ct = default);
    Task<IReadOnlyList<StatItem>> GetStatsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AnalyticsPoint>> GetProfitSeriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AnalyticsPoint>> GetLiquidationsByMarketAsync(CancellationToken ct = default);

    /// Collateral price history for one market (charts on the market page).
    Task<double[]> GetPriceSeriesAsync(string marketKey, CancellationToken ct = default);

    Task<LiquidationResult> LiquidateAsync(PositionItem position, CancellationToken ct = default);
}
