using System.Collections.ObjectModel;
using System.Windows.Threading;
using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

/// Rolling console feed + node health. Will be backed by AppLogger and the
/// live provider once they land.
public sealed class MockSystemLog : ISystemLog
{
    private static readonly string[] InfoLines =
    {
        "poll positions chainId=8453 -> {0} rows in {1}ms",
        "health scan: {2} liquidatable, {3} at-risk",
        "graphql markets(first:25) 200 OK {1}ms",
        "ws ping {4}ms",
        "block head advanced to {5}",
        "candidate threshold check ok ({3} tracked)",
    };

    private readonly DispatcherTimer _timer;
    private readonly Random _rng = new(4242);
    private readonly DateTime _started = DateTime.Now;
    private int _blockHead = 21_842_117;

    public ObservableCollection<LogEntry> Entries { get; } = new();
    public bool Paused { get; set; }

    public MockSystemLog()
    {
        for (var i = 6; i >= 1; i--) Push(PickInfo(), LogLevel.Info, ago: i * 3);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2800) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    public async Task<FeedHealth> GetHealthAsync(CancellationToken ct = default)
    {
        await Task.Delay(_rng.Next(150, 380), ct);
        var up = DateTime.Now - _started;
        return new FeedHealth
        {
            ApiLatencyMs = _rng.Next(180, 620),
            RpcLatencyMs = _rng.Next(38, 140),
            BlockHead = _blockHead.ToString("N0"),
            Uptime = $"{(int)up.TotalHours:00}:{up.Minutes:00}:{up.Seconds:00}",
            LastSync = DateTime.Now.ToString("HH:mm:ss"),
            TrackedMarkets = 8,
            TrackedPositions = 18
        };
    }

    public void Clear() => Entries.Clear();

    private void Tick()
    {
        if (Paused) return;
        // one in ~14 lines is a warning, keeps the console honest
        if (_rng.Next(14) == 0)
            Push("rpc slow response {1}ms, retry queued", LogLevel.Warn);
        else
            Push(PickInfo(), LogLevel.Info);
    }

    private string PickInfo() => InfoLines[_rng.Next(InfoLines.Length)];

    private void Push(string template, LogLevel level, int ago = 0)
    {
        _blockHead += _rng.Next(1, 3);
        var msg = string.Format(template,
            _rng.Next(14, 22),          // {0} rows
            _rng.Next(180, 900),        // {1} ms
            _rng.Next(0, 3),            // {2} liquidatable
            _rng.Next(2, 7),            // {3} at-risk / tracked
            _rng.Next(28, 90),          // {4} ping
            _blockHead.ToString("N0")); // {5} block

        Entries.Add(new LogEntry
        {
            Timestamp = DateTime.Now.AddSeconds(-ago),
            Level = level,
            Source = level == LogLevel.Warn ? "rpc" : _rng.Next(2) == 0 ? "api" : "monitor",
            Message = msg
        });
        while (Entries.Count > 200) Entries.RemoveAt(0);
    }
}
