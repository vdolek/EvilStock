using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Portu;

public sealed record PortuImportItem
{
    public required Guid ImportRunId { get; init; }

    public required ImportOutcome Outcome { get; init; }

    public required int NewTransactions { get; init; }

    /// <summary>
    /// Rows an earlier upload already brought.
    /// </summary>
    public required int KnownTransactions { get; init; }

    public required IReadOnlyList<string> NewPortfolios { get; init; }

    /// <summary>
    /// The symbols of the currencies and funds the file brought first.
    /// </summary>
    public required IReadOnlyList<string> NewAssets { get; init; }

    public required int PairedTransfers { get; init; }

    /// <summary>
    /// Transfers of every Portu account still waiting for the other side, which may come with another account's file.
    /// </summary>
    public required int UnpairedTransfers { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }
}
