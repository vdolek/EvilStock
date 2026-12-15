namespace EvilBrains.EvilStock.Api.Contract.ImportRuns;

/// <summary>
/// What a delete of the run takes back.
/// </summary>
public sealed record ImportRunDeletionItem
{
    public required int Transactions { get; init; }

    /// <summary>
    /// The account's portfolios left without transactions, which go too.
    /// </summary>
    public required int EmptyPortfolios { get; init; }

    /// <summary>
    /// The transactions of other runs paired with the run's, which come unpaired.
    /// </summary>
    public required int UnpairedTransfers { get; init; }

    /// <summary>
    /// The AnyCoin purchases whose arrival the run brought, which go whole.
    /// </summary>
    public required int Purchases { get; init; }
}
