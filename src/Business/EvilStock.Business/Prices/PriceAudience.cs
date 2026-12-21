namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// The users a price download leaves a run with, and the users holding each asset.
/// </summary>
internal sealed record PriceAudience(IReadOnlyList<Guid> UserIds, IReadOnlyDictionary<Guid, HashSet<Guid>> Holders)
{
    public static readonly Func<Guid, bool> Everything = static _ => true;

    /// <summary>
    /// The assets a user sees: those the user holds and those no user holds.
    /// </summary>
    public Func<Guid, bool> Shown(Guid userId)
    {
        return assetId => !this.Holders.TryGetValue(assetId, out var holders) || holders.Contains(userId);
    }
}
