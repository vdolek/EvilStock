using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// A transaction to store in a Pie's portfolio, with no <c>PieId</c> in the portfolio of the <c>Stock</c> outside Pies,
/// or with neither in the cash portfolio. <c>RawKey</c> names
/// the item of the source it comes from, also for the cash moves of a Pie; a split has none. A transfer in names the
/// transfer out it pairs with. A dividend names the ticker it comes from; a trade carries its fee in the currency of its
/// cash. A dividend carries what it paid before
/// the tax withheld at source.
/// </summary>
public sealed record PlannedTransaction(long? PieId, DateOnly Day, TransactionKind Kind, string DedupeKey, string Note, string? RawKey, IReadOnlyList<PlannedEntry> Entries)
{
    public PlannedTransaction? TransferOut { get; init; }

    public string? Stock { get; init; }

    public string? SubjectTicker { get; init; }

    public decimal? Fee { get; init; }

    public PlannedGross? Gross { get; init; }
}
