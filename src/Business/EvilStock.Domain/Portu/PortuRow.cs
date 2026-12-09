using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Portu;

/// <summary>
/// One row of a Portu export. <c>Quantity</c> is the positive number of units of a fund, <c>Value</c> the signed cash
/// amount in <c>Currency</c>; <c>Counterparty</c> is the other portfolio of a transfer.
/// </summary>
public sealed record PortuRow(
    int Line,
    DateOnly Day,
    string Portfolio,
    TransactionKind Kind,
    string Type,
    string? Counterparty,
    string? Symbol,
    string? Isin,
    decimal? Quantity,
    decimal? Price,
    decimal Value,
    string Currency,
    IReadOnlyList<string> Columns,
    string DedupeKey);
