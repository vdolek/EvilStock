using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Xrp;

/// <summary>
/// The account that sent a transaction pays its fee in drops; <c>Date</c> counts seconds from 2000-01-01 UTC.
/// </summary>
public sealed record XrplTransaction(
    string Account,
    string Fee,
    string Hash,
    long Date,
    [property: JsonPropertyName("ledger_index")] long LedgerIndex);
