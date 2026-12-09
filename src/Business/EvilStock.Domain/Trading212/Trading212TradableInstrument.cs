namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// <c>Type</c> is STOCK, ETF or another kind of instrument.
/// </summary>
public sealed record Trading212TradableInstrument(string Ticker, string Type, string Isin, string CurrencyCode);
