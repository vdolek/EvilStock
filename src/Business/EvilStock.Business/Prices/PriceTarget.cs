using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// An asset to download from <c>From</c>; <c>QuoteSymbol</c> is the currency its price must come in.
/// </summary>
internal sealed record PriceTarget(Guid AssetId, PriceSource Source, string PriceSymbol, string? QuoteSymbol, DateOnly From);
