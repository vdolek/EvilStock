using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The transactions of a selection as the user reads them: a paired transfer is one row, a paired payment for coins a
/// buy, one coin paired with another an exchange; an unpaired transfer in is a deposit, out a withdrawal. Dust and the
/// cash a platform moves itself for a trade are left out.
/// </summary>
public static class TransactionJournal
{
    /// <summary>
    /// The rows of the selected portfolios from <paramref name="from"/> to <paramref name="to"/>, the newest first;
    /// <paramref name="from"/> defaults to the selection's first transaction. A transfer is a row of the selection where
    /// either side is selected.
    /// </summary>
    public static IReadOnlyList<JournalRow> Calculate(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        DateOnly? from,
        DateOnly to)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, to);
        var start = from ?? ledger.FirstDayOf(portfolioIds) ?? to;
        var rows = new List<JournalRow>();

        if (ledger.FirstDay is not { } firstBooked)
            return rows;

        for (var day = firstBooked; day <= to; day = day.AddDays(1))
        {
            var booked = ledger.BookDay(day);

            if (day >= start)
                rows.AddRange(DayRows(ledger, booked, portfolioIds));
        }

        rows.Reverse();

        return rows;
    }

    public static JournalGroup GroupOf(JournalKind kind)
    {
        return kind switch
        {
            JournalKind.Buy => JournalGroup.Buys,
            JournalKind.Sell => JournalGroup.Sells,
            JournalKind.Deposit or JournalKind.Vesting => JournalGroup.Deposits,
            JournalKind.Withdrawal => JournalGroup.Withdrawals,
            JournalKind.Dividend or JournalKind.CapitalReturn or JournalKind.Interest or JournalKind.Reward or JournalKind.StakingReward => JournalGroup.Income,
            JournalKind.Fee => JournalGroup.Fees,
            JournalKind.Transfer => JournalGroup.Transfers,
            JournalKind.Exchange or JournalKind.CurrencyExchange or JournalKind.StockSplit or JournalKind.SpinOff or JournalKind.Merger => JournalGroup.Other,
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The rows of one day of one kind, asset and portfolio as one, in the order of their first row.
    /// </summary>
    public static IReadOnlyList<JournalRow> GroupByDay(IReadOnlyList<JournalRow> rows)
    {
        return rows
            .GroupBy(static row => (row.Day, row.Kind, row.AssetId, row.GivenAssetId, row.PortfolioId, row.OtherPortfolioId, row.CurrencyId))
            .Select(static group => group.Skip(1).Aggregate(group.First(), Join))
            .ToArray();
    }

    public static JournalSummary Summarize(IEnumerable<JournalRow> rows)
    {
        var summary = new JournalSummary(0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        foreach (var row in rows)
        {
            var counted = summary with { Count = summary.Count + 1, Realized = summary.Realized + row.Realized };

            summary = GroupOf(row.Kind) switch
            {
                JournalGroup.Buys => counted with { Bought = counted.Bought - row.Amount, Buys = counted.Buys + 1 },
                JournalGroup.Sells => counted with { Sold = counted.Sold + row.Amount, Sales = counted.Sales + 1 },
                JournalGroup.Deposits => counted with { Deposits = counted.Deposits + row.Amount },
                JournalGroup.Withdrawals => counted with { Withdrawals = counted.Withdrawals - row.Amount },
                JournalGroup.Income => counted with { Income = counted.Income + row.Amount },
                JournalGroup.Fees => counted with { Fees = counted.Fees - row.Amount },
                JournalGroup.Transfers or JournalGroup.Other => counted,
                _ => throw new UnreachableException(),
            };
        }

        return summary;
    }

    private static JournalRow Join(JournalRow first, JournalRow next)
    {
        return first with
        {
            TransactionIds = [.. first.TransactionIds, .. next.TransactionIds],
            Quantity = first.Quantity + next.Quantity,
            GivenQuantity = first.GivenQuantity + next.GivenQuantity,
            CurrencyAmount = first.CurrencyAmount + next.CurrencyAmount,
            Amount = first.Amount + next.Amount,
            Realized = first.Realized + next.Realized,
            Fee = first.Fee is null && next.Fee is null ? null : (first.Fee ?? 0) + (next.Fee ?? 0),
            Note = string.Equals(first.Note, next.Note, StringComparison.Ordinal) ? first.Note : null,
        };
    }

    /// <summary>
    /// The rows of a booked day in booked order.
    /// </summary>
    internal static IEnumerable<JournalRow> DayRows(InvestmentLedger ledger, List<BookedTransaction> booked, IReadOnlySet<Guid> portfolioIds)
    {
        var transferIns = booked
            .Where(static transaction => transaction.Transaction.Kind == TransactionKind.TransferIn && transaction.OtherPortfolioId is not null)
            .ToDictionary(static transaction => transaction.Transaction.TransferOutTransactionId!.Value);

        foreach (var transaction in booked)
        {
            var (kind, portfolioId) = (transaction.Transaction.Kind, transaction.Transaction.PortfolioId);

            if (transaction.Dust || (kind == TransactionKind.TransferIn && transaction.OtherPortfolioId is not null))
                continue;

            if (kind == TransactionKind.TransferOut && transferIns.TryGetValue(transaction.Transaction.Id, out var transferIn))
            {
                if ((portfolioIds.Contains(portfolioId) || portfolioIds.Contains(transferIn.Transaction.PortfolioId)) && !PlatformMove(ledger, transaction, transferIn, booked))
                    yield return Paired(ledger, transaction, transferIn);
            }
            else if (portfolioIds.Contains(portfolioId))
            {
                yield return Single(ledger, transaction);
            }
        }
    }

    /// <summary>
    /// Whether a paired transfer moves only cash that a sale or a payout of the source received or a buy of the target
    /// paid the same day, as a platform does itself around a trade or a dividend.
    /// </summary>
    private static bool PlatformMove(InvestmentLedger ledger, BookedTransaction transferOut, BookedTransaction transferIn, List<BookedTransaction> booked)
    {
        if (transferOut.Entries.Concat(transferIn.Entries).Any(entry => ledger.Asset(entry.Asset).Kind != AssetKind.Currency) || transferOut.Entries is not [var moved])
            return false;

        return booked.Exists(other => other.Transaction.Day == transferOut.Transaction.Day && (PaidOut(other, transferOut, moved) || PaidFor(other, transferIn, moved)));
    }

    /// <summary>
    /// Whether a sale or a payout of the source received the cash a platform then moved.
    /// </summary>
    private static bool PaidOut(BookedTransaction other, BookedTransaction transferOut, BookedEntry moved)
    {
        return other.Transaction.Kind is TransactionKind.Sell or TransactionKind.Dividend or TransactionKind.CapitalReturn
            && other.Transaction.PortfolioId == transferOut.Transaction.PortfolioId
            && other.Entries.Exists(entry => entry.Asset == moved.Asset && entry.Quantity == -moved.Quantity);
    }

    /// <summary>
    /// Whether a buy of the target paid the cash a platform moved there.
    /// </summary>
    private static bool PaidFor(BookedTransaction other, BookedTransaction transferIn, BookedEntry moved)
    {
        return other.Transaction.Kind == TransactionKind.Buy
            && other.Transaction.PortfolioId == transferIn.Transaction.PortfolioId
            && other.Entries.Exists(entry => entry.Asset == moved.Asset && entry.Quantity == moved.Quantity);
    }

    private static JournalRow Paired(InvestmentLedger ledger, BookedTransaction transferOut, BookedTransaction transferIn)
    {
        var given = transferOut.Entries.FindAll(static entry => entry.Quantity < 0);
        var received = transferIn.Entries.FindAll(static entry => entry.Quantity > 0);
        var cashGiven = given.TrueForAll(entry => ledger.Asset(entry.Asset).Kind == AssetKind.Currency);
        var bought = received.Find(entry => ledger.Asset(entry.Asset).Kind != AssetKind.Currency && !given.Exists(other => other.Asset == entry.Asset));
        var sameOrOther = transferIn.Transaction.PortfolioId == transferOut.Transaction.PortfolioId ? (Guid?)null : transferIn.Transaction.PortfolioId;
        var row = new JournalRow(
            [transferOut.Transaction.Id, transferIn.Transaction.Id],
            transferOut.Transaction.Day,
            JournalKind.Transfer,
            transferOut.Transaction.PortfolioId,
            sameOrOther,
            AssetId: null,
            Quantity: null,
            GivenAssetId: null,
            GivenQuantity: null,
            CurrencyId: null,
            CurrencyAmount: null,
            given.Sum(static entry => entry.Market),
            Realized: 0,
            Fee: null,
            transferOut.Transaction.Note ?? transferIn.Transaction.Note);

        if (bought != default && cashGiven)
            return Described(ledger, row with { Kind = JournalKind.Buy, PortfolioId = transferIn.Transaction.PortfolioId, OtherPortfolioId = sameOrOther is null ? null : transferOut.Transaction.PortfolioId }, [.. given, bought], bought);

        if (bought != default)
        {
            return row with
            {
                Kind = JournalKind.Exchange,
                AssetId = ledger.AssetId(bought.Asset),
                Quantity = bought.Quantity,
                GivenAssetId = ledger.AssetId(given[0].Asset),
                GivenQuantity = -given.Where(entry => entry.Asset == given[0].Asset).Sum(static entry => entry.Quantity),
                Amount = bought.Market,
            };
        }

        var pieces = given.FindAll(entry => ledger.Asset(entry.Asset).Kind != AssetKind.Currency);

        return Described(ledger, row, given, pieces.Count > 0 ? pieces[0] : null) with { Amount = given.Sum(static entry => entry.Market) };
    }

    private static JournalKind SplitKind(CorporateAction? corporate)
    {
        return corporate?.Kind switch
        {
            CorporateEventKind.SpinOff => JournalKind.SpinOff,
            CorporateEventKind.Merger => JournalKind.Merger,
            _ => JournalKind.StockSplit,
        };
    }

    private static JournalRow Single(InvestmentLedger ledger, BookedTransaction booked)
    {
        var transaction = booked.Transaction;
        var kind = transaction.Kind switch
        {
            TransactionKind.Buy => JournalKind.Buy,
            TransactionKind.Sell => JournalKind.Sell,
            TransactionKind.Deposit or TransactionKind.TransferIn => JournalKind.Deposit,
            TransactionKind.Withdrawal or TransactionKind.TransferOut => JournalKind.Withdrawal,
            TransactionKind.Dividend => JournalKind.Dividend,
            TransactionKind.CapitalReturn => JournalKind.CapitalReturn,
            TransactionKind.Interest => JournalKind.Interest,
            TransactionKind.Reward => JournalKind.Reward,
            TransactionKind.StakingReward => JournalKind.StakingReward,
            TransactionKind.Fee => JournalKind.Fee,
            TransactionKind.Exchange => JournalKind.Exchange,
            TransactionKind.CurrencyExchange => JournalKind.CurrencyExchange,
            TransactionKind.StockSplit => SplitKind(transaction.Corporate),
            TransactionKind.Vesting => JournalKind.Vesting,
            _ => throw new UnreachableException(),
        };

        var row = new JournalRow(
            [transaction.Id],
            transaction.Day,
            kind,
            transaction.PortfolioId,
            OtherPortfolioId: null,
            AssetId: null,
            Quantity: null,
            GivenAssetId: null,
            GivenQuantity: null,
            CurrencyId: null,
            CurrencyAmount: null,
            Amount: 0,
            booked.Entries.Sum(static entry => entry.Realized),
            transaction.Fee,
            transaction.Note);

        var pieces = booked.Entries.FindAll(entry => ledger.Asset(entry.Asset).Kind != AssetKind.Currency);
        var swaps = kind is JournalKind.Exchange or JournalKind.Merger;
        var main = swaps ? Piece(pieces, received: true) : Piece(pieces, received: null);
        var described = Described(ledger, row, booked.Entries, main);

        if (swaps && Piece(pieces, received: false) is { } given)
            described = described with { GivenAssetId = ledger.AssetId(given.Asset), GivenQuantity = -given.Quantity, Amount = main?.Market ?? described.Amount };

        // A dividend is about the asset it comes from.
        return transaction.SubjectAssetId is { } subjectAssetId ? described with { AssetId = subjectAssetId } : described;
    }

    /// <summary>
    /// The first piece received, given, or either.
    /// </summary>
    private static BookedEntry? Piece(List<BookedEntry> pieces, bool? received)
    {
        var index = pieces.FindIndex(entry => received is not { } way || (entry.Quantity > 0) == way);

        return index < 0 ? null : pieces[index];
    }

    /// <summary>
    /// The row with its asset, its pieces and its cash: the amount is the signed value of the cash, or of the pieces
    /// where there is no cash.
    /// </summary>
    private static JournalRow Described(InvestmentLedger ledger, JournalRow row, List<BookedEntry> entries, BookedEntry? main)
    {
        var cash = entries.FindAll(entry => ledger.Asset(entry.Asset).Kind == AssetKind.Currency);
        var currencies = cash.Select(static entry => entry.Asset).Distinct().ToList();
        var valued = cash.Count > 0 ? cash : entries;
        var about = main?.Asset ?? (currencies is [var only] ? only : null);

        return row with
        {
            AssetId = about is { } asset ? ledger.AssetId(asset) : null,
            Quantity = main is { } held ? entries.Where(entry => entry.Asset == held.Asset).Sum(static entry => Math.Abs(entry.Quantity)) : null,
            CurrencyId = currencies is [var currency] ? ledger.AssetId(currency) : null,
            CurrencyAmount = currencies is [_] ? cash.Sum(static entry => entry.Quantity) : null,
            Amount = valued.Sum(static entry => entry.Quantity < 0 ? -entry.Market : entry.Market),
        };
    }
}
