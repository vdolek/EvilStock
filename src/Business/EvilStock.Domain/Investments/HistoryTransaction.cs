namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A transaction with its entries; a transfer in names the transfer out it pairs with. A confirmed transfer is an
/// unpaired one the user took for a deposit or a withdrawal. A dividend or a return of capital names the asset it
/// comes from; a trade carries its fee in the currency of its cash. A dividend carries what it paid before the tax
/// withheld at source in the currency <c>GrossAssetId</c>. A split with a <c>Corporate</c> action is a spin-off or a
/// merger.
/// </summary>
public sealed record HistoryTransaction(
    Guid Id,
    Guid PortfolioId,
    DateOnly Day,
    TransactionKind Kind,
    Guid? TransferOutTransactionId,
    bool Confirmed,
    IReadOnlyList<HistoryEntry> Entries,
    Guid? SubjectAssetId = null,
    decimal? Fee = null,
    string? Note = null,
    decimal? GrossAmount = null,
    Guid? GrossAssetId = null,
    CorporateAction? Corporate = null);
