namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

/// <summary>
/// The splits keyed by their timestamp.
/// </summary>
public sealed record YahooEvents(IReadOnlyDictionary<string, YahooSplit>? Splits = null);
