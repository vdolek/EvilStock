namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// The instruments a Pie holds or targets.
/// </summary>
public sealed record Trading212PieComposition(long Id, IReadOnlySet<string> Tickers);
