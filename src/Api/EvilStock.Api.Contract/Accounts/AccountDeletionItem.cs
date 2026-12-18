namespace EvilBrains.EvilStock.Api.Contract.Accounts;

/// <summary>
/// What a delete of the account takes with it.
/// </summary>
public sealed record AccountDeletionItem
{
    public required int Portfolios { get; init; }

    public required int Transactions { get; init; }

    public required int ImportRuns { get; init; }

    public required int WalletAddresses { get; init; }

    /// <summary>
    /// The transactions of other accounts paired with the account's, which come unpaired.
    /// </summary>
    public required int UnpairedTransfers { get; init; }

    /// <summary>
    /// The AnyCoin purchases of other accounts whose arrival the account holds, which go whole.
    /// </summary>
    public required int Purchases { get; init; }
}
