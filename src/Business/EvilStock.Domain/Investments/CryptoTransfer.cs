namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// An unpaired transfer of a coin; <c>Quantity</c> is positive. <c>TransactionId</c> is the blockchain transaction
/// where the source names it.
/// </summary>
public sealed record CryptoTransfer(Guid Id, TransactionKind Kind, DateOnly Day, Guid AccountId, Guid AssetId, decimal Quantity, string? TransactionId);
