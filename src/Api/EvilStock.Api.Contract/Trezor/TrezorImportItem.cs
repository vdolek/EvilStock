using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Trezor;

public sealed record TrezorImportItem
{
    public required Guid ImportRunId { get; init; }

    public required ImportOutcome Outcome { get; init; }

    public required int NewTransactions { get; init; }

    /// <summary>
    /// Transactions an earlier upload already brought.
    /// </summary>
    public required int KnownTransactions { get; init; }

    /// <summary>
    /// The coins whose portfolio the files created.
    /// </summary>
    public required IReadOnlyList<string> NewPortfolios { get; init; }

    /// <summary>
    /// The symbols of the coins the files brought first.
    /// </summary>
    public required IReadOnlyList<string> NewAssets { get; init; }

    /// <summary>
    /// Transfers of the coin accounts and AnyCoin purchases the upload paired.
    /// </summary>
    public required int PairedTransfers { get; init; }

    /// <summary>
    /// Transfers of the account still waiting for the other side, by day; dust among them.
    /// </summary>
    public required IReadOnlyList<UnpairedTransferItem> UnpairedTransfers { get; init; }

    /// <summary>
    /// The tokens no price source knows, which were not stored.
    /// </summary>
    public required IReadOnlyList<string> SkippedTokens { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }
}
