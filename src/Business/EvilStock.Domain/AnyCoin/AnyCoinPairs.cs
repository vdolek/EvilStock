namespace EvilBrains.EvilStock.Domain.AnyCoin;

/// <summary>
/// The purchases paired with their arrivals, and the arrivals more than one purchase fits.
/// </summary>
public sealed record AnyCoinPairs(IReadOnlyList<AnyCoinPair> Pairs, IReadOnlyList<AnyCoinArrival> Ambiguous);
