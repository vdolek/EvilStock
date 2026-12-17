using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Transactions;

public sealed record TransactionAssetItem
{
    /// <summary>
    /// What joins the asset across sources; the address of its detail.
    /// </summary>
    public required string Key { get; init; }

    public required string Name { get; init; }

    public required string Symbol { get; init; }

    public required AssetKind Kind { get; init; }
}
