using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// An asset as its prices are downloaded; <c>QuoteSymbol</c> is the symbol of its quote asset.
/// </summary>
public sealed record PricedAsset(Guid Id, Guid? QuoteAssetId, PriceSource PriceSource, string? PriceSymbol, string Symbol, string? Isin, string? QuoteSymbol);
