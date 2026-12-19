namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// An asset priced in its <c>QuoteAssetId</c>; the koruna has none and its price is always one. <c>Ticker</c> is the
/// exchange's symbol where the source keys the asset by its own code.
/// </summary>
public sealed record HistoryAsset(Guid Id, AssetKind Kind, Guid? QuoteAssetId, string Symbol, string? Isin = null, string? Name = null, string? Ticker = null)
{
    /// <summary>
    /// The symbol shown for the asset.
    /// </summary>
    public string ShownSymbol => this.Ticker ?? this.Symbol;
}
