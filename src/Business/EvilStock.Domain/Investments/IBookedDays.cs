namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// Watches a ledger booking a range: once before its first day, then after each day with the unrealized profit the
/// transfers across the selection carried in so far by portfolio and asset, where the range counts them.
/// </summary>
internal interface IBookedDays
{
    public void Starting();

    public void Booked(DateOnly day, List<BookedTransaction> booked, IReadOnlyDictionary<(int Portfolio, int Asset), decimal>? carried);
}
