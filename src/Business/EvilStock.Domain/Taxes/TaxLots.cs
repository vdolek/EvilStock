using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The FIFO lots of stocks, funds and coins by account, and what left each account, for the tax report.
/// </summary>
public static class TaxLots
{
    /// <summary>
    /// The lots and disposals of every account up to <paramref name="to"/>; <paramref name="accounts"/> maps each
    /// portfolio to its account.
    /// </summary>
    public static TaxLotSet Calculate(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlyDictionary<Guid, Guid> accounts,
        DateOnly to)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, to);
        var book = new TaxLotBook(ledger, assets, accounts);

        if (ledger.FirstDay is { } firstDay)
        {
            for (var day = firstDay; day <= to; day = day.AddDays(1))
            {
                foreach (var booked in ledger.BookDay(day))
                    book.Book(booked);
            }
        }

        var open = book.OpenLots();
        var czkPrices = new Dictionary<Guid, decimal>();

        foreach (var assetId in open.Select(static lot => lot.AssetId).Distinct())
        {
            if (ledger.IndexOf(assetId) is { } index && ledger.CzkPrice(index) is { } price)
                czkPrices[assetId] = price;
        }

        return new TaxLotSet(book.Disposals, open, book.Grants, book.Rewards, book.Warnings, czkPrices);
    }
}
