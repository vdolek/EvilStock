using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// An asset to download from <c>From</c>; <c>QuoteSymbol</c> is the currency its price must come in. Without a
/// <c>PriceSymbol</c> the download looks for one.
/// </summary>
public sealed record PriceTarget(Guid AssetId, PriceSource Source, string? PriceSymbol, string Symbol, string? Isin, string? QuoteSymbol, DateOnly From);
