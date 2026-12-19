using EvilBrains.EvilStock.Business.Investments;

namespace EvilBrains.EvilStock.Business.Assets;

public interface IAssetDetailService
{
    /// <summary>
    /// The asset of <paramref name="key"/> in the selection, chosen as by the investment history.
    /// </summary>
    public Task<AssetDetailResult> GetAssetDetail(
        string key,
        SelectionQuery selectionQuery,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token);
}
