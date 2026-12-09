using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Portu;

/// <summary>
/// A Portu transfer without a pair; <c>Note</c> is the type of its row.
/// </summary>
public sealed record PortuTransfer(Guid Id, TransactionKind Kind, DateOnly Day, string Portfolio, string? Note, IReadOnlyList<HistoryEntry> Entries);
