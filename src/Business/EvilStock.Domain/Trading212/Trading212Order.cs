namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// <c>Side</c> is BUY or SELL.
/// </summary>
public sealed record Trading212Order(long Id, string Side, Trading212Instrument Instrument);
