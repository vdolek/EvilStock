using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.AnyCoin;

public sealed record AnyCoinImportItem
{
    public required Guid ImportRunId { get; init; }

    public required ImportOutcome Outcome { get; init; }

    public required int NewPurchases { get; init; }

    /// <summary>
    /// Purchases an earlier upload already brought.
    /// </summary>
    public required int KnownPurchases { get; init; }

    /// <summary>
    /// Purchases the upload paired with their arrival in the wallet.
    /// </summary>
    public required int PairedPurchases { get; init; }

    /// <summary>
    /// The account's purchases still waiting for their arrival, by day; they are not booked.
    /// </summary>
    public required IReadOnlyList<AnyCoinPurchaseItem> WaitingPurchases { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }
}
