namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// The users a price download leaves a run with, the users who need each asset and the first day of each user.
/// </summary>
internal sealed record PriceAudience(
    IReadOnlyList<Guid> UserIds,
    IReadOnlyDictionary<Guid, HashSet<Guid>> Holders,
    IReadOnlyDictionary<Guid, DateOnly> FirstDays)
{
    /// <summary>
    /// A user sees the assets they need and those no user needs, and the years their rates need: from the year
    /// before their first transaction, as a rate is downloaded from a week before 1 January.
    /// </summary>
    public PriceViewer Viewer(Guid userId)
    {
        var firstDay = this.FirstDays.TryGetValue(userId, out var day) ? day : (DateOnly?)null;

        return new PriceViewer(
            assetId => !this.Holders.TryGetValue(assetId, out var holders) || holders.Contains(userId),
            year => firstDay is { } first && first.Year - 1 <= year,
            user => user == userId);
    }
}
