using EvilBrains.EvilStock.Business.Investments;

namespace EvilBrains.EvilStock.Business.Assets;

public interface IAssetHoldingService
{
    /// <summary>
    /// The assets of the selection, chosen as by <see cref="IInvestmentHistoryService.GetInvestmentHistory"/>.
    /// </summary>
    public Task<AssetHoldingsResult> GetAssetHoldings(
        SelectionQuery selectionQuery,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token);
}
