using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Prices;

public sealed record PriceDownloadSourceItem
{
    public required DataSource Source { get; init; }

    public required ImportOutcome Outcome { get; init; }

    /// <summary>
    /// Days that had no price before.
    /// </summary>
    public required int NewRows { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }
}
