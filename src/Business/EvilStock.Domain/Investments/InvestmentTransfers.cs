namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The transfers of every portfolio, paired and valued as the history books them.
/// </summary>
public static class InvestmentTransfers
{
    /// <summary>
    /// The transfers up to <paramref name="to"/>. The transactions need only be the transfers and the trades of what they
    /// move, the prices those of what they move.
    /// </summary>
    public static TransferSet Calculate(IReadOnlyList<HistoryAsset> assets, IReadOnlyList<HistoryPrice> prices, IReadOnlyList<HistoryTransaction> transactions, DateOnly to)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, to);
        var unpaired = new List<Guid>();
        var values = new Dictionary<Guid, decimal?>();

        for (var day = ledger.FirstDay ?? to; day <= to; day = day.AddDays(1))
        {
            foreach (var booked in ledger.BookDay(day))
            {
                if (booked.Dust || booked.Transaction.Kind is not (TransactionKind.TransferOut or TransactionKind.TransferIn))
                    continue;

                values[booked.Transaction.Id] = booked.Priced ? booked.Market : null;

                if (booked.OtherPortfolioId is null && !booked.Transaction.Confirmed)
                    unpaired.Add(booked.Transaction.Id);
            }
        }

        return new TransferSet(unpaired, values);
    }
}
