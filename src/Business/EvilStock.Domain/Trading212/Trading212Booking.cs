using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// Turns the items of the source into transactions of the portfolio outside Pies and of the Pies' portfolios. A Pie's
/// portfolio holds no cash: its trade and its dividend move the cash from or to the portfolio outside Pies.
/// </summary>
public static class Trading212Booking
{
    private const int CashDecimals = 2;

    private const string Trade = "TRADE";

    // A Pie's order fills its instruments together.
    private static readonly TimeSpan GroupGap = TimeSpan.FromMinutes(10);

    public static Trading212BookingResult Book(Trading212BookingInput input)
    {
        var holdings = new List<Trading212Holding>(input.Holdings);
        var transactions = new List<PlannedTransaction>();
        var warnings = new List<string>();

        BookOrders(input, holdings, transactions, warnings);
        BookSplits(input.Splits, holdings, transactions);
        BookDividends(input, holdings, transactions);
        BookCash(input, transactions, warnings);

        return new Trading212BookingResult(transactions, warnings);
    }

    private static void BookOrders(Trading212BookingInput input, List<Trading212Holding> holdings, List<PlannedTransaction> transactions, List<string> warnings)
    {
        var fills = input.Orders
            .Where(static item => item.Fill is not null)
            .OrderBy(static item => item.Fill!.FilledAt)
            .ThenBy(static item => item.Fill!.Id)
            .ToList();

        foreach (var group in Groups(fills))
        {
            var groupPie = GroupPie(group, input.Pies);

            foreach (var (order, fill) in group.Select(static item => (item.Order, item.Fill!)))
            {
                var ticker = order.Instrument.Ticker;
                var day = PragueCalendar.Day(fill.FilledAt);
                var buy = string.Equals(order.Side, "BUY", StringComparison.Ordinal);

                if (!string.Equals(fill.Type, Trade, StringComparison.Ordinal) || !(buy || string.Equals(order.Side, "SELL", StringComparison.Ordinal)) || input.Unsupported.Contains(ticker))
                {
                    warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{ticker} {day:yyyy-MM-dd}: provedení {fill.Type} {order.Side} se neukládá"));

                    continue;
                }

                var pieId = PieOf(ticker, groupPie, input.Pies);

                if (pieId is null && input.Pies.Count > 0)
                    warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{ticker} {day:yyyy-MM-dd}: Pie nejde určit, obchod je mimo Pies"));

                var pieces = Math.Abs(fill.Quantity) * (buy ? 1 : -1);
                var cash = Math.Abs(fill.WalletImpact.NetValue) * (buy ? -1 : 1);
                var key = string.Create(CultureInfo.InvariantCulture, $"order:{fill.Id}");
                var trade = new PlannedTransaction(
                    pieId,
                    day,
                    buy ? TransactionKind.Buy : TransactionKind.Sell,
                    key,
                    ticker,
                    key,
                    [new PlannedEntry(Ticker: null, fill.WalletImpact.Currency, cash), new PlannedEntry(ticker, Currency: null, pieces)]);

                if (buy)
                    transactions.AddRange(MoveCash(pieId, toPie: true, day, key, ticker, fill.WalletImpact.Currency, -cash));

                transactions.Add(trade);

                if (!buy)
                    transactions.AddRange(MoveCash(pieId, toPie: false, day, key, ticker, fill.WalletImpact.Currency, cash));

                holdings.Add(new Trading212Holding(pieId, ticker, day, pieces));
            }
        }
    }

    /// <summary>
    /// Every portfolio holding the instrument the day before gets its pieces times the ratio less one.
    /// </summary>
    private static void BookSplits(IReadOnlyList<Trading212Split> splits, List<Trading212Holding> holdings, List<PlannedTransaction> transactions)
    {
        foreach (var split in splits.OrderBy(static split => split.Day))
        {
            var key = string.Create(CultureInfo.InvariantCulture, $"split:{split.Ticker}:{split.Day:yyyy-MM-dd}");

            foreach (var (pieId, held) in HeldBefore(holdings, split.Ticker, split.Day))
            {
                var change = held * (split.Ratio - 1);

                transactions.Add(new PlannedTransaction(pieId, split.Day, TransactionKind.StockSplit, key, split.Ticker, RawKey: null, [new PlannedEntry(split.Ticker, Currency: null, change)]));
                holdings.Add(new Trading212Holding(pieId, split.Ticker, split.Day, change));
            }
        }
    }

    /// <summary>
    /// A payout is shared by the pieces each portfolio holds the day before it; the largest share takes the rounding,
    /// and a payout nobody holds goes outside Pies.
    /// </summary>
    private static void BookDividends(Trading212BookingInput input, List<Trading212Holding> holdings, List<PlannedTransaction> transactions)
    {
        foreach (var dividend in input.Dividends.OrderBy(static dividend => dividend.PaidOn))
        {
            var ticker = dividend.Instrument.Ticker;
            var day = PragueCalendar.Day(dividend.PaidOn);
            var kind = dividend.Type.Contains("RETURN_OF_CAPITAL", StringComparison.Ordinal) ? TransactionKind.CapitalReturn : TransactionKind.Dividend;
            var key = $"dividend:{dividend.Reference}";
            var holders = HeldBefore(holdings, ticker, day);
            var total = holders.Sum(static holder => holder.Held);

            var shares = holders.Count == 0
                ? [new Share(PieId: null, dividend.Amount)]
                : holders.ConvertAll(holder => new Share(holder.PieId, Math.Round(dividend.Amount * holder.Held / total, CashDecimals, MidpointRounding.AwayFromZero)));

            var largest = shares.FindIndex(share => Math.Abs(share.Amount) == shares.Max(static other => Math.Abs(other.Amount)));

            shares[largest] = shares[largest] with { Amount = shares[largest].Amount + dividend.Amount - shares.Sum(static share => share.Amount) };

            foreach (var (pieId, amount) in shares)
            {
                transactions.Add(new PlannedTransaction(pieId, day, kind, key, ticker, key, [new PlannedEntry(Ticker: null, dividend.Currency, amount)]));
                transactions.AddRange(MoveCash(pieId, toPie: false, day, key, ticker, dividend.Currency, amount));
            }
        }
    }

    /// <summary>
    /// A deposit without a fee in its minute and with a part of a unit is a correction of the tax withheld from
    /// dividends.
    /// </summary>
    private static void BookCash(Trading212BookingInput input, List<PlannedTransaction> transactions, List<string> warnings)
    {
        var feeMinutes = input.ReadTransactions
            .Where(static transaction => string.Equals(transaction.Type, "FEE", StringComparison.Ordinal))
            .Select(static transaction => Minute(transaction.DateTime))
            .ToHashSet();

        foreach (var item in input.Transactions.OrderBy(static transaction => transaction.DateTime))
        {
            var day = PragueCalendar.Day(item.DateTime);
            var taxCorrection = !feeMinutes.Contains(Minute(item.DateTime)) && decimal.Truncate(item.Amount) != item.Amount;

            TransactionKind? kind = item.Type switch
            {
                "DEPOSIT" when taxCorrection => TransactionKind.Dividend,
                "DEPOSIT" => TransactionKind.Deposit,
                "WITHDRAW" => TransactionKind.Withdrawal,
                "FEE" => TransactionKind.Fee,
                "TRANSFER" => item.Amount >= 0 ? TransactionKind.Deposit : TransactionKind.Withdrawal,
                "INTEREST_ON_FREE_CASH" or "LENDING_INTEREST" => TransactionKind.Interest,
                _ => null,
            };

            if (kind is not { } known)
            {
                warnings.Add(string.Create(CultureInfo.InvariantCulture, $"Pohyb {item.Type} {day:yyyy-MM-dd} se neukládá"));

                continue;
            }

            var key = $"transaction:{item.Reference}";
            var note = known == TransactionKind.Dividend ? "Úprava srážkové daně" : item.Type;

            transactions.Add(new PlannedTransaction(PieId: null, day, known, key, note, key, [new PlannedEntry(Ticker: null, item.Currency, item.Amount)]));
        }
    }

    /// <summary>
    /// The paired transfer of a Pie's cash: from outside Pies into the Pie, or back; none outside Pies.
    /// </summary>
    private static List<PlannedTransaction> MoveCash(long? pieId, bool toPie, DateOnly day, string key, string note, string currency, decimal amount)
    {
        if (pieId is null)
            return [];

        // A payout shared by Pies moves cash from each of them.
        var cashKey = string.Create(CultureInfo.InvariantCulture, $"{key}:cash:{pieId}");
        var transferOut = new PlannedTransaction(toPie ? null : pieId, day, TransactionKind.TransferOut, cashKey, note, RawKey: null, [new PlannedEntry(Ticker: null, currency, -amount)]);
        var transferIn = new PlannedTransaction(toPie ? pieId : null, day, TransactionKind.TransferIn, cashKey, note, RawKey: null, [new PlannedEntry(Ticker: null, currency, amount)]) { TransferOut = transferOut };

        return [transferOut, transferIn];
    }

    private static List<List<Trading212OrderItem>> Groups(List<Trading212OrderItem> fills)
    {
        var groups = new List<List<Trading212OrderItem>>();

        foreach (var item in fills)
        {
            if (groups.Count == 0 || item.Fill!.FilledAt - groups[^1][^1].Fill!.FilledAt > GroupGap)
                groups.Add([]);

            groups[^1].Add(item);
        }

        return groups;
    }

    /// <summary>
    /// The one Pie holding the most of the group's instruments, at least half of them.
    /// </summary>
    private static long? GroupPie(List<Trading212OrderItem> group, IReadOnlyList<Trading212PieComposition> pies)
    {
        var tickers = group
            .Select(static item => item.Order.Instrument.Ticker)
            .ToHashSet(StringComparer.Ordinal);

        var counts = pies
            .Select(pie => (pie.Id, Count: tickers.Count(pie.Tickers.Contains)))
            .Where(static pie => pie.Count > 0)
            .OrderByDescending(static pie => pie.Count)
            .ToList();

        return counts is [var best, ..] && (counts.Count == 1 || counts[1].Count < best.Count) && best.Count * 2 >= tickers.Count
            ? best.Id
            : null;
    }

    /// <summary>
    /// The group's Pie where it holds the instrument, else the only Pie holding it, else none.
    /// </summary>
    private static long? PieOf(string ticker, long? groupPie, IReadOnlyList<Trading212PieComposition> pies)
    {
        if (groupPie is { } id && pies.Any(pie => pie.Id == id && pie.Tickers.Contains(ticker)))
            return id;

        var holders = pies
            .Where(pie => pie.Tickers.Contains(ticker))
            .ToList();

        return holders is [var only] ? only.Id : null;
    }

    private static List<Holder> HeldBefore(List<Trading212Holding> holdings, string ticker, DateOnly day)
    {
        return
        [
            .. holdings
                .Where(holding => string.Equals(holding.Ticker, ticker, StringComparison.Ordinal) && holding.Day < day)
                .GroupBy(static holding => holding.PieId)
                .Select(static group => new Holder(group.Key, group.Sum(static holding => holding.Quantity)))
                .Where(static holder => holder.Held > 0)
                .OrderBy(static holder => holder.PieId ?? -1),
        ];
    }

    private static DateTimeOffset Minute(DateTimeOffset moment)
    {
        var utc = moment.ToUniversalTime();

        return new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, 0, TimeSpan.Zero);
    }

    /// <summary>
    /// The pieces a portfolio holds.
    /// </summary>
    private sealed record Holder(long? PieId, decimal Held);

    /// <summary>
    /// A portfolio's part of a payout.
    /// </summary>
    private sealed record Share(long? PieId, decimal Amount);
}
