namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// An asset priced in its <c>QuoteAssetId</c>; the koruna has none and its price is always one.
/// </summary>
public sealed record HistoryAsset(Guid Id, AssetKind Kind, Guid? QuoteAssetId, string Symbol, string? Isin = null, string? Name = null, string? ShownSymbol = null)
{
    /// <summary>
    /// The symbol shown for the asset.
    /// </summary>
    public string ShownSymbol { get; init; } = ShownSymbol ?? Symbol;
}
