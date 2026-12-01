namespace MorphoLiquidator.Models;

public enum PositionStatus
{
    Healthy,
    AtRisk,
    Liquidatable
}

public enum FillStatus
{
    Filled,
    Pending,
    Failed
}

public enum FeedState
{
    Normal,
    Empty,
    Error
}

public enum PageKey
{
    Dashboard,
    Positions,
    Markets,
    Activity,
    Analytics,
    Settings
}
