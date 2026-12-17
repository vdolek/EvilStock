using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Revolut;

/// <summary>
/// A transaction a row brings to the portfolio of its coin; <c>DedupeKey</c> is the row's key and the part of the row it
/// books, <c>TransferOutKey</c> the dedupe key of the transfer out a transfer in pairs with, <c>Fee</c> what a buy or a
/// sale paid Revolut in the currency of its cash.
/// </summary>
public sealed record RevolutTransaction(
    RevolutRow Row,
    string Portfolio,
    TransactionKind Kind,
    string DedupeKey,
    IReadOnlyList<RevolutEntry> Entries,
    string? TransferOutKey = null,
    decimal? Fee = null);
