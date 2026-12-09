using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Prices;

public sealed record PriceSourceStateItem
{
    public required DataSource Source { get; init; }

    /// <summary>
    /// The held assets the source prices.
    /// </summary>
    public required int AssetCount { get; init; }

    public ImportRunItem? LastRun { get; init; }
}
