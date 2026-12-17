namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The monthly deposit a projection adds: none, the average of the history, or the trend of the history.
/// </summary>
public enum DepositMode
{
    None,

    Average,

    Trend,
}
