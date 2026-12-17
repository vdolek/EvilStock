namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A transaction with its entries; a transfer in names the transfer out it pairs with. A confirmed transfer is an
/// unpaired one the user took for a deposit or a withdrawal. A dividend or a return of capital names the asset it
/// comes from.
/// </summary>
public sealed record HistoryTransaction(
    Guid Id,
    Guid PortfolioId,
    DateOnly Day,
    TransactionKind Kind,
    Guid? TransferOutTransactionId,
    bool Confirmed,
    IReadOnlyList<HistoryEntry> Entries,
    Guid? SubjectAssetId = null);
