namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// What the records hold of an instrument, or with no <c>Ticker</c> of the cash in <c>Currency</c>, in a Pie's portfolio
/// or with no <c>PieId</c> outside Pies.
/// </summary>
public sealed record Trading212Balance(long? PieId, string? Ticker, string? Currency, decimal Quantity);
