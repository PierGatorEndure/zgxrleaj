using System.Collections.ObjectModel;
using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

/// Local data feed used to drive the UI. Produces a realistic Base/Morpho-shaped
/// dataset and simulates request latency. Swap this out for the live feed later.
///
/// Instances are stable: the same PositionItem/MarketItem objects are returned on
/// every call and only their values are nudged, so the UI can update in place
/// (no list rebuild / flicker) on background refreshes.
public sealed class MockMarketDataService : IMarketDataService
{
    private readonly Random _rng = new(20260214);
    private readonly List<MarketSeed> _marketSeeds;
    private readonly List<PositionSeed> _positionSeeds;
    private readonly List<MarketItem> _markets;
    private readonly List<PositionItem> _positions;
    private readonly ObservableCollection<ActivityItem> _activity = new();

    public FeedState State { get; set; } = FeedState.Normal;

    public MockMarketDataService()
    {
        _marketSeeds = BuildMarkets();
        _markets = _marketSeeds.Select(s => new MarketItem
        {
            UniqueKey = s.Key,
            CollateralSymbol = s.Collateral,
            LoanSymbol = s.Loan,
            Lltv = s.Lltv,
            TotalSupplyUsd = s.Supply,
            TotalBorrowUsd = s.Borrow,
            SupplyApy = s.SupplyApy,
            BorrowApy = s.BorrowApy,
            LiquidityUsd = s.Supply - s.Borrow,
            Accent = s.Accent
        }).ToList();

        _positionSeeds = BuildPositions();
        _positions = _positionSeeds.Select(s => new PositionItem
        {
            User = s.User,
            Market = s.Market,
            CollateralSymbol = s.Collateral,
            BorrowSymbol = s.Loan,
            Lltv = s.Lltv,
            CollateralUsd = s.CollateralUsd,
            BorrowUsd = s.BorrowUsd,
            HealthFactor = s.HealthFactor,
            Trend = Sparkline(14, s.HealthFactor < 1 ? -1 : s.HealthFactor < 1.15 ? 0 : 1)
        }).ToList();

        SeedActivity();
    }

    // ---------- public API ----------

    public async Task<IReadOnlyList<MarketItem>> GetMarketsAsync(CancellationToken ct = default)
    {
        await SimulateLatency(ct);
        ThrowIfError();
        if (State == FeedState.Empty) return Array.Empty<MarketItem>();

        for (var i = 0; i < _markets.Count; i++)
        {
            var m = _markets[i];
            var s = _marketSeeds[i];
            m.TotalSupplyUsd = Jitter(s.Supply, 0.02);
            m.TotalBorrowUsd = Jitter(s.Borrow, 0.03);
            m.LiquidityUsd = m.TotalSupplyUsd - m.TotalBorrowUsd;
            m.SupplyApy = Math.Round(Jitter(s.SupplyApy, 0.06), 3);
            m.BorrowApy = Math.Round(Jitter(s.BorrowApy, 0.06), 3);
        }
        return _markets;
    }

    public async Task<IReadOnlyList<PositionItem>> GetPositionsAsync(CancellationToken ct = default)
    {
        await SimulateLatency(ct);
        ThrowIfError();
        if (State == FeedState.Empty) return Array.Empty<PositionItem>();

        for (var i = 0; i < _positions.Count; i++)
        {
            var p = _positions[i];
            var s = _positionSeeds[i];
            // nudge around the seed so values drift but stay bounded
            p.CollateralUsd = Jitter(s.CollateralUsd, 0.02);
            p.BorrowUsd = Jitter(s.BorrowUsd, 0.03);
            p.HealthFactor = Math.Round(s.HealthFactor * (1 + (_rng.NextDouble() - 0.5) * 0.03), 4);
        }
        return _positions;
    }

    public async Task<IReadOnlyList<ActivityItem>> GetActivityAsync(CancellationToken ct = default)
    {
        await SimulateLatency(ct);
        ThrowIfError();
        if (State == FeedState.Empty) return Array.Empty<ActivityItem>();
        return _activity.ToList();
    }

    public async Task<IReadOnlyList<StatItem>> GetStatsAsync(CancellationToken ct = default)
    {
        await SimulateLatency(ct);
        ThrowIfError();
        if (State == FeedState.Empty) return Array.Empty<StatItem>();

        var liquidatable = _positions.Count(p => p.HealthFactor < 1.0);
        var atRisk = _positions.Count(p => p.HealthFactor is >= 1.0 and < 1.15);
        var netPnl = _activity.Where(a => a.Status == FillStatus.Filled).Sum(a => a.ProfitUsd);

        return new List<StatItem>
        {
            new()
            {
                Label = "Positions monitored",
                Value = _positions.Count.ToString("N0"),
                Delta = "+3 last hour", DeltaPositive = true,
                IconGlyph = "\uE8A9", Accent = "#4F7CFF", Sparkline = Sparkline(16, 1)
            },
            new()
            {
                Label = "Liquidatable now",
                Value = liquidatable.ToString(),
                Delta = atRisk + " at risk", DeltaPositive = false,
                IconGlyph = "\uE945", Accent = "#EF4444", Sparkline = Sparkline(16, -1)
            },
            new()
            {
                Label = "Net P&L (24h)",
                Value = "$" + netPnl.ToString("N0"),
                Delta = "+12.4%", DeltaPositive = true,
                IconGlyph = "\uE9F2", Accent = "#22C55E", Sparkline = Sparkline(16, 1)
            },
            new()
            {
                Label = "Fill success rate",
                Value = "98.2%",
                Delta = "-0.3%", DeltaPositive = false,
                IconGlyph = "\uEA18", Accent = "#2DD4BF", Sparkline = Sparkline(16, 0)
            }
        };
    }

    public async Task<IReadOnlyList<AnalyticsPoint>> GetProfitSeriesAsync(CancellationToken ct = default)
    {
        await SimulateLatency(ct);
        ThrowIfError();
        if (State == FeedState.Empty) return Array.Empty<AnalyticsPoint>();

        var labels = new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun",
                             "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        double acc = 400;
        return labels.Select(l =>
        {
            acc += (_rng.NextDouble() - 0.35) * 260;
            acc = Math.Max(60, acc);
            return new AnalyticsPoint { Label = l, Value = Math.Round(acc) };
        }).ToList();
    }

    public async Task<IReadOnlyList<AnalyticsPoint>> GetLiquidationsByMarketAsync(CancellationToken ct = default)
    {
        await SimulateLatency(ct);
        ThrowIfError();
        if (State == FeedState.Empty) return Array.Empty<AnalyticsPoint>();

        return _marketSeeds.Take(6).Select(m => new AnalyticsPoint
        {
            Label = m.Collateral + "/" + m.Loan,
            Value = _rng.Next(4, 42)
        }).ToList();
    }

    public async Task<double[]> GetPriceSeriesAsync(string marketKey, CancellationToken ct = default)
    {
        await SimulateLatency(ct);
        ThrowIfError();
        if (State == FeedState.Empty) return Array.Empty<double>();
        // deterministic-ish walk per market so the chart is stable between opens
        var seed = Math.Abs(marketKey.GetHashCode()) % 97;
        var rng = new Random(seed + 11);
        var pts = new double[48];
        double v = 40 + rng.NextDouble() * 30;
        for (var i = 0; i < pts.Length; i++)
        {
            v += (rng.NextDouble() - 0.48) * 6;
            v = Math.Clamp(v, 8, 96);
            pts[i] = v;
        }
        return pts;
    }

    public async Task<LiquidationResult> LiquidateAsync(PositionItem position, CancellationToken ct = default)
    {
        await Task.Delay(900, ct); // submit -> inclusion -> confirmation
        ThrowIfError();

        if (position.HealthFactor >= 1.0)
            return new LiquidationResult(false, 0, 0, 0, "Position is healthy — nothing to liquidate.");

        var repaid = position.BorrowUsd * Math.Min(1.0, 0.3 + _rng.NextDouble() * 0.7);
        var lif = position.IncentiveFactor;
        var seized = repaid * lif;
        var profit = seized - repaid;

        var fill = new ActivityItem
        {
            Timestamp = DateTime.Now,
            Market = position.Market,
            User = position.User,
            RepaidUsd = Math.Round(repaid, 2),
            SeizedUsd = Math.Round(seized, 2),
            ProfitUsd = Math.Round(profit, 2),
            Status = FillStatus.Filled
        };
        _activity.Insert(0, fill);
        while (_activity.Count > 40) _activity.RemoveAt(_activity.Count - 1);

        // position is closed out once liquidated (keep seeds index-aligned)
        var idx = _positions.IndexOf(position);
        if (idx >= 0)
        {
            _positions.RemoveAt(idx);
            _positionSeeds.RemoveAt(idx);
        }

        return new LiquidationResult(true, fill.RepaidUsd, fill.SeizedUsd, fill.ProfitUsd,
            $"Liquidated {position.Market} · +${fill.ProfitUsd:N2}");
    }

    // ---------- generators ----------

    private static List<MarketSeed> BuildMarkets() => new()
    {
        new("0xa1", "WETH", "USDC", 0.86, 42_500_000, 31_200_000, 0.031, 0.052, "#627EEA"),
        new("0xb2", "wbBTC", "USDC", 0.86, 28_900_000, 19_400_000, 0.011, 0.038, "#F7931A"),
        new("0xc3", "wstETH", "WETH", 0.945, 61_300_000, 44_800_000, 0.021, 0.029, "#2DD4BF"),
        new("0xd4", "cbETH", "WETH", 0.93, 18_700_000, 12_100_000, 0.019, 0.027, "#4F7CFF"),
        new("0xe5", "USDC", "WETH", 0.77, 9_400_000, 5_600_000, 0.048, 0.061, "#2775CA"),
        new("0xf6", "cbBTC", "USDC", 0.915, 22_100_000, 16_900_000, 0.014, 0.041, "#F7931A"),
        new("0x17", "WETH", "USDbC", 0.815, 6_800_000, 4_100_000, 0.036, 0.055, "#8A92B2"),
        new("0x28", "DEGEN", "WETH", 0.73, 1_250_000, 640_000, 0.002, 0.121, "#A855F7"),
    };

    private List<PositionSeed> BuildPositions()
    {
        var seeds = new List<(double hf, double collat, string market, string c, string l, double lltv)>
        {
            (0.91, 182_400, "WETH / USDC", "WETH", "USDC", 0.86),
            (0.965, 54_900, "wbBTC / USDC", "wbBTC", "USDC", 0.86),
            (0.988, 310_500, "wstETH / WETH", "wstETH", "WETH", 0.945),
            (1.02, 22_750, "cbETH / WETH", "cbETH", "WETH", 0.93),
            (1.06, 96_300, "WETH / USDC", "WETH", "USDC", 0.86),
            (1.09, 12_480, "USDC / WETH", "USDC", "WETH", 0.77),
            (1.13, 145_900, "cbBTC / USDC", "cbBTC", "USDC", 0.915),
            (1.21, 8_300, "DEGEN / WETH", "DEGEN", "WETH", 0.73),
            (1.28, 260_000, "wstETH / WETH", "wstETH", "WETH", 0.945),
            (1.34, 41_600, "WETH / USDbC", "WETH", "USDbC", 0.815),
            (1.41, 73_200, "wbBTC / USDC", "wbBTC", "USDC", 0.86),
            (1.52, 19_950, "cbETH / WETH", "cbETH", "WETH", 0.93),
            (1.63, 128_400, "WETH / USDC", "WETH", "USDC", 0.86),
            (1.78, 55_300, "cbBTC / USDC", "cbBTC", "USDC", 0.915),
            (1.94, 210_700, "wstETH / WETH", "wstETH", "WETH", 0.945),
            (2.15, 33_800, "USDC / WETH", "USDC", "WETH", 0.77),
            (2.48, 88_100, "wbBTC / USDC", "wbBTC", "USDC", 0.86),
            (3.10, 14_600, "DEGEN / WETH", "DEGEN", "WETH", 0.73),
        };

        return seeds.Select(s => new PositionSeed
        {
            User = RandomAddress(),
            Market = s.market,
            Collateral = s.c,
            Loan = s.l,
            Lltv = s.lltv,
            CollateralUsd = s.collat,
            BorrowUsd = s.collat * s.lltv / s.hf,
            HealthFactor = s.hf
        }).ToList();
    }

    private void SeedActivity()
    {
        for (var i = 0; i < 9; i++)
        {
            var seed = _positionSeeds[_rng.Next(_positionSeeds.Count)];
            var repaid = seed.BorrowUsd * (0.3 + _rng.NextDouble() * 0.6);
            var seized = repaid * (seed.Lltv >= 0.86 ? 1.15 : 1.15 / (1 - 0.3 * seed.Lltv));
            _activity.Add(new ActivityItem
            {
                Timestamp = DateTime.Now.AddMinutes(-_rng.Next(3, 720)),
                Market = seed.Market,
                User = seed.User,
                RepaidUsd = Math.Round(repaid, 2),
                SeizedUsd = Math.Round(seized, 2),
                ProfitUsd = Math.Round(seized - repaid, 2),
                Status = i == 4 ? FillStatus.Failed : FillStatus.Filled
            });
        }
        var sorted = _activity.OrderByDescending(a => a.Timestamp).ToList();
        _activity.Clear();
        foreach (var a in sorted) _activity.Add(a);
    }

    private string RandomAddress()
    {
        const string hex = "0123456789abcdef";
        var chars = new char[40];
        for (var i = 0; i < 40; i++) chars[i] = hex[_rng.Next(16)];
        return "0x" + new string(chars);
    }

    private double Jitter(double value, double amount) =>
        Math.Round(value * (1 + (_rng.NextDouble() - 0.5) * amount), 2);

    private double[] Sparkline(int n, int drift)
    {
        var pts = new double[n];
        double v = 50 + _rng.NextDouble() * 20;
        for (var i = 0; i < n; i++)
        {
            v += (_rng.NextDouble() - 0.5) * 12 + drift * 1.6;
            v = Math.Clamp(v, 5, 100);
            pts[i] = v;
        }
        return pts;
    }

    private async Task SimulateLatency(CancellationToken ct) =>
        await Task.Delay(_rng.Next(320, 780), ct);

    private void ThrowIfError()
    {
        if (State == FeedState.Error)
            throw new DataFeedException("Upstream feed did not respond (503). Retry shortly.");
    }

    private sealed record MarketSeed(string Key, string Collateral, string Loan, double Lltv,
        double Supply, double Borrow, double SupplyApy, double BorrowApy, string Accent);

    private sealed class PositionSeed
    {
        public string User = "";
        public string Market = "";
        public string Collateral = "";
        public string Loan = "";
        public double Lltv;
        public double CollateralUsd;
        public double BorrowUsd;
        public double HealthFactor;
    }
}
