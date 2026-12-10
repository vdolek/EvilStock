namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// One row of a Trezor Suite export. <c>Address</c> is the account's own address on a received transaction and the
/// recipient of the row otherwise; <c>Fee</c> and <c>Amount</c> are not negative, zero where empty. <c>Day</c> is the
/// day in Prague.
/// </summary>
public sealed record TrezorRow(
    int Line,
    DateOnly Day,
    TrezorRowType Type,
    string TransactionId,
    decimal Fee,
    string FeeUnit,
    string Address,
    decimal Amount,
    string AmountUnit,
    IReadOnlyList<string> Columns);
