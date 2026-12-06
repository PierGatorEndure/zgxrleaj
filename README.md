# morpho-liquidator

Desktop terminal for Morpho Blue liquidations on Base. Watches borrow
positions, tracks health factors as they move, surfaces the ones crossing the
liquidation line and keeps a fill log with P&L.

WPF / .NET 8. Built it because I wanted a liquidation dashboard that runs
natively on Windows, without a browser tab and three node processes next to it.

## What it does

- positions table: health factor, collateral, debt, distance to liquidation,
  color coded and sortable by health
- candidates panel with one-click liquidate and a batch mode for everything
  that is eligible right now
- markets overview (LLTV, utilization, supply/borrow APY) with a per-market
  page: price chart, positions in that market, its fills
- activity log and P&L analytics; charts are hand drawn, no chart library
- alerts feed with severity filters and unread badges
- execution page: session wallet, gas profile, slippage, tx history
- system page: feed health (API/RPC latency, block head, uptime) and a rolling
  console

Dark terminal UI, collapsible sidebar, everything updates live.

## Quick start

    cd src
    dotnet build
    cd MorphoLiquidator
    dotnet run

Windows 10/11 with the .NET 8 desktop runtime. No keys needed for monitoring.

## Status

The feed currently runs on a bundled Base snapshot while the GraphQL/RPC
client is being finished. Signed execution (real liquidate txs) comes after
that, behind the toggle on the Execution page.

## Known issues

- table headers drift by scrollbar width on short lists
- sparkline autoscale makes flat series look noisier than they are
- clearing the console filter jumps scroll position

## Layout

    src/MorphoLiquidator        app (views, viewmodels, theme, feed)
    src/MorphoLiquidator.Tests  unit tests

## License

MIT
