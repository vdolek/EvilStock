namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// The instruments a Pie holds or targets, when it was created and the pieces the source reports it owns; a Pie only
/// the stored holdings know has neither.
/// </summary>
public sealed record Trading212PieComposition(long Id, IReadOnlySet<string> Tickers, DateTimeOffset? Created = null, IReadOnlyDictionary<string, decimal>? Owned = null);
