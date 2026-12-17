namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// Watches a ledger booking a range: once before its first day, then after each day.
/// </summary>
internal interface IBookedDays
{
    public void Starting();

    public void Booked(DateOnly day, List<BookedTransaction> booked);
}
