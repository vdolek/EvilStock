namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A transaction with its entries; a transfer in names the transfer out it pairs with.
/// </summary>
public sealed record HistoryTransaction(Guid Id, Guid PortfolioId, DateOnly Day, TransactionKind Kind, Guid? TransferOutTransactionId, IReadOnlyList<HistoryEntry> Entries);
