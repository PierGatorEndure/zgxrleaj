using System.Windows.Threading;
using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

/// Alert feed with a background emitter. Replace with real candidate/fill
/// events from the monitor loop.
public sealed class MockAlertService : IAlertService
{
    private readonly List<AlertItem> _alerts = new();
    private readonly DispatcherTimer _emitTimer;
    private readonly Random _rng = new(777);

    public event Action? AlertsChanged;

    public int UnreadCount => _alerts.Count(a => !a.IsRead);

    public MockAlertService()
    {
        Seed();
        _emitTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(24) };
        _emitTimer.Tick += (_, _) => Emit();
        _emitTimer.Start();
    }

    public async Task<IReadOnlyList<AlertItem>> GetAlertsAsync(CancellationToken ct = default)
    {
        await Task.Delay(_rng.Next(180, 420), ct);
        return _alerts.ToList();
    }

    public void MarkAllRead()
    {
        foreach (var a in _alerts) a.IsRead = true;
        AlertsChanged?.Invoke();
    }

    public void Clear()
    {
        _alerts.Clear();
        AlertsChanged?.Invoke();
    }

    private void Seed()
    {
        Add("Position crossed the liquidation line", "wstETH / WETH · HF 0.981 · est. seize $41.2K", "wstETH / WETH", AlertSeverity.Critical, 4);
        Add("New candidate approaching threshold", "WETH / USDC · HF 1.04 and falling", "WETH / USDC", AlertSeverity.Warning, 17);
        Add("Fill confirmed", "cbBTC / USDC · repaid $18,940 · +$2,131", "cbBTC / USDC", AlertSeverity.Info, 38);
        Add("Feed latency above threshold", "graphql p95 1.8s over the last 5 min", "", AlertSeverity.Warning, 62);
        Add("Position recovered", "wbBTC / USDC · HF back to 1.11 after collateral top-up", "wbBTC / USDC", AlertSeverity.Info, 95);
        Add("Fill confirmed", "WETH / USDbC · repaid $6,204 · +$893", "WETH / USDbC", AlertSeverity.Info, 140);
        Add("Oracle price deviation", "DEGEN / WETH chainlink feed moved 2.1% in one block", "DEGEN / WETH", AlertSeverity.Warning, 210);
    }

    private void Emit()
    {
        var roll = _rng.Next(3);
        switch (roll)
        {
            case 0:
                Add("New candidate approaching threshold", "WETH / USDC · HF 1.06, watching", "WETH / USDC", AlertSeverity.Warning, 0);
                break;
            case 1:
                Add("Fill confirmed", "cbETH / WETH · repaid $9,120 · +$1,044", "cbETH / WETH", AlertSeverity.Info, 0);
                break;
            default:
                Add("Health scan complete", "18 positions checked, 0 changes", "", AlertSeverity.Info, 0);
                break;
        }
    }

    private void Add(string title, string message, string market, AlertSeverity severity, int minutesAgo)
    {
        _alerts.Insert(0, new AlertItem
        {
            Timestamp = DateTime.Now.AddMinutes(-minutesAgo),
            Title = title,
            Message = message,
            Market = market,
            Severity = severity
        });
        while (_alerts.Count > 30) _alerts.RemoveAt(_alerts.Count - 1);
        AlertsChanged?.Invoke();
    }
}
