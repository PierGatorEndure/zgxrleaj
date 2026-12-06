using MorphoLiquidator.Models;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.Tests;

public class MockFeedTests
{
    [Fact]
    public async Task Positions_include_liquidatable_candidates()
    {
        var feed = new MockMarketDataService();
        var positions = await feed.GetPositionsAsync();

        Assert.NotEmpty(positions);
        Assert.Contains(positions, p => p.Status == PositionStatus.Liquidatable);
        Assert.Contains(positions, p => p.Status == PositionStatus.Healthy);
    }

    [Fact]
    public async Task Positions_keep_identity_between_polls()
    {
        var feed = new MockMarketDataService();
        var first = await feed.GetPositionsAsync();
        var second = await feed.GetPositionsAsync();

        // same instances so the UI can update rows in place
        Assert.Equal(first.Count, second.Count);
        Assert.All(first.Zip(second), pair => Assert.Same(pair.First, pair.Second));
    }

    [Fact]
    public async Task Liquidate_rejects_healthy_position()
    {
        var feed = new MockMarketDataService();
        var healthy = (await feed.GetPositionsAsync()).First(p => p.HealthFactor > 1.5);

        var result = await feed.LiquidateAsync(healthy);

        Assert.False(result.Success);
        Assert.Equal(0, result.ProfitUsd);
    }

    [Fact]
    public async Task Liquidate_fills_and_removes_position()
    {
        var feed = new MockMarketDataService();
        var before = await feed.GetPositionsAsync();
        var candidate = before.First(p => p.HealthFactor < 1.0);
        var countBefore = before.Count;

        var result = await feed.LiquidateAsync(candidate);
        var after = await feed.GetPositionsAsync();
        var activity = await feed.GetActivityAsync();

        Assert.True(result.Success);
        Assert.True(result.ProfitUsd > 0);
        Assert.Equal(result.SeizedUsd - result.RepaidUsd, result.ProfitUsd, 6);
        Assert.Equal(countBefore - 1, after.Count);
        Assert.DoesNotContain(after, p => p.User == candidate.User);
        Assert.Contains(activity, a => a.ProfitUsd == result.ProfitUsd);
    }

    [Fact]
    public async Task Error_state_throws_feed_exception()
    {
        var feed = new MockMarketDataService { State = FeedState.Error };
        await Assert.ThrowsAsync<DataFeedException>(() => feed.GetPositionsAsync());
    }

    [Fact]
    public async Task Empty_state_returns_no_rows()
    {
        var feed = new MockMarketDataService { State = FeedState.Empty };
        Assert.Empty(await feed.GetPositionsAsync());
        Assert.Empty(await feed.GetMarketsAsync());
        Assert.Empty(await feed.GetStatsAsync());
    }

    [Fact]
    public async Task Stats_cover_the_four_dashboard_tiles()
    {
        var feed = new MockMarketDataService();
        var stats = await feed.GetStatsAsync();
        Assert.Equal(4, stats.Count);
        Assert.All(stats, s => Assert.False(string.IsNullOrEmpty(s.Label)));
    }

    [Fact]
    public async Task Markets_have_consistent_utilization()
    {
        var feed = new MockMarketDataService();
        var markets = await feed.GetMarketsAsync();

        Assert.NotEmpty(markets);
        Assert.All(markets, m => Assert.InRange(m.Utilization, 0, 1));
    }
}
