namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// A bar without a close has <see langword="null"/>.
/// </summary>
public sealed record YahooQuote(IReadOnlyList<decimal?>? Close = null);
