using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Revolut;

public sealed record RevolutImportItem
{
    public required Guid ImportRunId { get; init; }

    public required ImportOutcome Outcome { get; init; }

    public required int NewRows { get; init; }

    /// <summary>
    /// Rows an earlier upload already brought.
    /// </summary>
    public required int KnownRows { get; init; }

    /// <summary>
    /// The symbols of the coins and currencies the file brought first.
    /// </summary>
    public required IReadOnlyList<string> NewAssets { get; init; }

    /// <summary>
    /// The new coins no source prices; trades of the coins price them.
    /// </summary>
    public required IReadOnlyList<string> NewAssetsWithoutPriceSource { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }
}
