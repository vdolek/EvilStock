namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The state and the indicators of a selection of portfolios, day by day, computed from transactions and prices.
/// </summary>
public static class InvestmentHistory
{
    /// <summary>
    /// The days from <paramref name="from"/> to <paramref name="to"/>; <paramref name="from"/> defaults to the
    /// selection's first transaction, or to <paramref name="to"/> without one, and is not after it. Each of the
    /// <paramref name="parts"/> counts from the selection's first day; all of them are booked in one pass.
    /// </summary>
    public static HistorySet Calculate(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        IReadOnlyList<IReadOnlySet<Guid>> parts,
        DateOnly? from,
        DateOnly to)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, to);

        var firstSelectedDay = ledger.FirstDayOf(portfolioIds) ?? to;
        var selected = new SelectionTotals(ledger, portfolioIds, from ?? firstSelectedDay);
        var total = from is null ? selected : new SelectionTotals(ledger, portfolioIds, firstSelectedDay);
        var partTotals = parts
            .Select(part => new SelectionTotals(ledger, part, selected.FirstDay))
            .ToList();

        List<SelectionTotals> selections = [selected];

        if (total != selected)
            selections.Add(total);

        selections.AddRange(partTotals);

        // A selection's days before its first booked day hold nothing, so all start on the earliest of them.
        var firstDay = selections.Min(static selection => selection.FirstDay);
        var firstBooked = ledger.FirstDay is { } ledgerStart && ledgerStart < firstDay ? ledgerStart : firstDay;

        for (var day = firstBooked; day <= to; day = day.AddDays(1))
        {
            var booked = ledger.BookDay(day);

            foreach (var selection in selections)
                selection.BookDay(day, booked);
        }

        var selectedHistory = selected.History(to);

        return new HistorySet(
            selectedHistory,
            total == selected ? selectedHistory : total.History(to),
            partTotals.Select(part => part.History(to)).ToArray());
    }
}
