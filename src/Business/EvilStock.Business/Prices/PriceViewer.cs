namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// What of a price download one user sees: the assets and the years of rates.
/// </summary>
internal sealed record PriceViewer(Func<Guid, bool> ShowsAsset, Func<int, bool> ShowsYear, Func<Guid, bool> ShowsUser)
{
    public static readonly PriceViewer Everything = new(static _ => true, static _ => true, static _ => true);
}
