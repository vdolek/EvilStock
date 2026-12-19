namespace EvilBrains.EvilStock.Business.Assets;

public interface IAssetDetailService
{
    /// <summary>
    /// The asset of <paramref name="key"/> in the selection, chosen as by the investment history.
    /// </summary>
    public Task<AssetDetailResult> GetAssetDetail(
        string key,
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token);
}
