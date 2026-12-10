using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Revolut;

/// <summary>
/// A transaction a row brings; <c>DedupeKey</c> is the row's key and the part of the row it books.
/// </summary>
public sealed record RevolutTransaction(RevolutRow Row, TransactionKind Kind, string DedupeKey, IReadOnlyList<RevolutEntry> Entries);
