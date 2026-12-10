namespace EvilBrains.EvilStock.Domain.Revolut;

/// <summary>
/// One row of a Revolut statement. <c>Coin</c> is the symbol as the statement writes it, <c>Quantity</c> is positive and
/// <c>Time</c> is the time in Prague. <c>Key</c> tells the row apart from every other one, identical rows by their order.
/// </summary>
public sealed record RevolutRow(
    int Line,
    string Coin,
    RevolutRowType Type,
    decimal Quantity,
    RevolutMoney? Value,
    RevolutMoney? Fees,
    DateTime Time,
    IReadOnlyList<string> Columns,
    string Key)
{
    public DateOnly Day => DateOnly.FromDateTime(this.Time);
}
