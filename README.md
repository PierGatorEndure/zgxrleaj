# morpho-liquidator

Desktop terminal for liquidating Morpho Blue positions on Base. It watches
borrow positions, tracks health factors as they move, flags the ones that
cross the liquidation line and keeps a fill log with P&L. Native Windows app
on .NET 8 and WPF, no browser, no node processes humming in the background.

Most Morpho liquidation bots are headless TypeScript, Rust or Go processes
that log to a file. This started as the view I wanted on top of one: what
positions exist, how unhealthy they are, what a liquidation would seize, what
the fills earned. The monitoring part is here, the signing part comes next.

## What it does

- positions table with health factor, collateral, debt and how far each
  position is from liquidation, color coded, worst first
- candidates panel with one-click liquidate and a batch mode for everything
  eligible right now
- markets overview (LLTV, utilization, supply/borrow APY) and a per-market
  page with its price chart, positions and fills
- activity log and P&L analytics, charts hand drawn, no chart library
- alerts feed with severity filters and unread badges
- execution page for the session wallet, gas profile and tx history
- system page with feed health (API/RPC latency, block head, uptime) and a
  rolling console

## How it decides

A position is liquidatable when its health factor drops below 1, meaning the
debt outweighs what the collateral supports at the market's LLTV. Anything
below 1.15 counts as at-risk and lands in the candidates panel. Seized
collateral is priced with Morpho's liquidation incentive factor: a flat 1.15
for markets with LLTV at or above 0.86, and `1.15 / (1 - 0.3 * LLTV)` below
that. The math lives in `Models/PositionItem.cs` and is covered by tests.

## Quick start

    cd src
    dotnet build
    cd MorphoLiquidator
    dotnet run

Windows 10/11 with the .NET 8 desktop runtime. No keys needed for monitoring.

## Status

The feed runs on a bundled Base snapshot while the GraphQL/RPC client is
being finished. Signed execution (real liquidate txs) comes after that,
behind the toggle on the Execution page.

## Known issues

- table headers drift by scrollbar width on short lists
- sparkline autoscale makes flat series look noisier than they are
- clearing the console filter jumps scroll position

## Layout

    src/MorphoLiquidator        app (views, viewmodels, theme, feed)
    src/MorphoLiquidator.Tests  unit tests

## License

MIT
