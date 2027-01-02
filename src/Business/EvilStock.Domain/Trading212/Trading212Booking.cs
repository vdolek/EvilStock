using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// Turns the items of the source into transactions of the cash portfolio, of the Pies' portfolios and of the portfolio
/// of each stock outside Pies. Only the cash portfolio holds cash: a trade and a dividend elsewhere move the cash from
/// or to it.
/// </summary>
public static class Trading212Booking
{
    private const int CashDecimals = 2;

    private const int GrossDecimals = 6;

    private const string Trade = "TRADE";

    // Choices of a Pie for tied groups tried at most.
    private const long MaxCombinations = 1 << 20;

    private const decimal PieceTolerance = 0.000001m;

    // A Pie's order fills its instruments together.
    private static readonly TimeSpan GroupGap = TimeSpan.FromMinutes(10);

    public static Trading212BookingResult Book(Trading212BookingInput input)
    {
        var holdings = new List<Trading212Holding>(input.Holdings);
        var transactions = new List<PlannedTransaction>();
        var warnings = new List<string>();
        var unstored = new List<Trading212Unstored>();

        BookOrders(input, holdings, transactions, new Notes(warnings, unstored));
        BookSplits(input, holdings, transactions);
        BookDividends(input, holdings, transactions);
        BookCash(input, transactions, new Notes(warnings, unstored));

        return new Trading212BookingResult(transactions, warnings, unstored);
    }

    private static void BookOrders(Trading212BookingInput input, List<Trading212Holding> holdings, List<PlannedTransaction> transactions, Notes notes)
    {
        var fills = input.Orders
            .Where(static item => item.Fill is not null)
            .OrderBy(static item => item.Fill!.FilledAt)
            .ThenBy(static item => item.Fill!.Id)
            .ToList();

        var groups = Groups(fills).ConvertAll(group => new OrderGroup(group, CreatedBefore(input.Pies, group[0].Fill!.FilledAt)));
        var candidates = groups.ConvertAll(GroupPies);
        var placed = ResolveTies(new Ties(groups, candidates, input, holdings));

        for (var index = 0; index < groups.Count; index++)
        {
            long? groupPie = candidates[index] is [var only] ? only : null;

            foreach (var item in groups[index].Items)
            {
                var pieId = placed.TryGetValue(item.Fill!.Id, out var placedPie) ? placedPie : PieOf(item.Order.Instrument.Ticker, groupPie, groups[index].Pies);

                BookFill(item, pieId, groups[index].Pies, input, holdings, transactions, notes);
            }
        }
    }

    private static void BookFill(Trading212OrderItem item, long? pieId, List<Trading212PieComposition> pies, Trading212BookingInput input, List<Trading212Holding> holdings, List<PlannedTransaction> transactions, Notes notes)
    {
        var order = item.Order;
        var fill = item.Fill!;
        var ticker = order.Instrument.Ticker;
        var day = PragueCalendar.Day(fill.FilledAt);
        var key = string.Create(CultureInfo.InvariantCulture, $"order:{fill.Id}");

        if (Pieces(item, input.Unsupported) is not { } pieces)
        {
            notes.Unstored.Add(new Trading212Unstored(key, string.Create(CultureInfo.InvariantCulture, $"{ticker} {day:yyyy-MM-dd}: provedení {fill.Type} {order.Side} se neukládá")));

            return;
        }

        if (pieId is null && pies.Exists(pie => pie.Tickers.Contains(ticker)))
            notes.Warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{ticker} {day:yyyy-MM-dd}: Pie nejde určit, obchod je v portfoliu akcie mimo Pies"));

        var stock = StockOf(pieId, ticker, input);

        var buy = pieces > 0;
        var cash = Math.Abs(fill.WalletImpact.NetValue) * (buy ? -1 : 1);
        var trade = new PlannedTransaction(
            pieId,
            day,
            buy ? TransactionKind.Buy : TransactionKind.Sell,
            key,
            ticker,
            key,
            [new PlannedEntry(Ticker: null, fill.WalletImpact.Currency, cash), new PlannedEntry(ticker, Currency: null, pieces)])
        { Stock = stock, Fee = Fee(fill.WalletImpact) };

        if (buy)
            transactions.AddRange(MoveCash(pieId, stock, toCash: false, day, key, ticker, fill.WalletImpact.Currency, -cash));

        transactions.Add(trade);

        if (!buy)
            transactions.AddRange(MoveCash(pieId, stock, toCash: true, day, key, ticker, fill.WalletImpact.Currency, cash));

        holdings.Add(new Trading212Holding(pieId, ticker, day, pieces));
    }

    /// <summary>
    /// The fees charged in the currency of the cash; none where the fill names no fee.
    /// </summary>
    private static decimal? Fee(Trading212WalletImpact impact)
    {
        var fees = impact.Taxes?
            .Where(tax => string.Equals(tax.Currency, impact.Currency, StringComparison.Ordinal))
            .Sum(static tax => Math.Abs(tax.Quantity));

        return fees is > 0 ? fees : null;
    }

    /// <summary>
    /// The pieces a traded fill adds, negative for a sale; none for another fill or an instrument not stored.
    /// </summary>
    private static decimal? Pieces(Trading212OrderItem item, IReadOnlySet<string> unsupported)
    {
        var fill = item.Fill!;

        if (!string.Equals(fill.Type, Trade, StringComparison.Ordinal) || unsupported.Contains(item.Order.Instrument.Ticker))
            return null;

        return item.Order.Side switch
        {
            "BUY" => Math.Abs(fill.Quantity),
            "SELL" => -Math.Abs(fill.Quantity),
            _ => null,
        };
    }

    /// <summary>
    /// Every portfolio holding the instrument the day before gets its pieces times the ratio less one.
    /// </summary>
    private static void BookSplits(Trading212BookingInput input, List<Trading212Holding> holdings, List<PlannedTransaction> transactions)
    {
        foreach (var split in input.Splits.OrderBy(static split => split.Day))
        {
            var key = string.Create(CultureInfo.InvariantCulture, $"split:{split.Ticker}:{split.Day:yyyy-MM-dd}");

            foreach (var (pieId, held) in HeldBefore(holdings, split.Ticker, split.Day))
            {
                var change = held * (split.Ratio - 1);

                var booked = new PlannedTransaction(pieId, split.Day, TransactionKind.StockSplit, key, split.Ticker, RawKey: null, [new PlannedEntry(split.Ticker, Currency: null, change)])
                { Stock = StockOf(pieId, split.Ticker, input) };

                transactions.Add(booked);
                holdings.Add(new Trading212Holding(pieId, split.Ticker, split.Day, change));
            }
        }
    }

    /// <summary>
    /// A payout is shared by the pieces each portfolio holds on its day; the largest share takes the rounding,
    /// and a payout nobody holds goes to the cash portfolio.
    /// </summary>
    private static void BookDividends(Trading212BookingInput input, List<Trading212Holding> holdings, List<PlannedTransaction> transactions)
    {
        foreach (var dividend in input.Dividends.OrderBy(static dividend => dividend.PaidOn))
        {
            var ticker = dividend.Instrument.Ticker;
            var day = PragueCalendar.Day(dividend.PaidOn);
            var kind = IsCapitalReturn(dividend) ? TransactionKind.CapitalReturn : TransactionKind.Dividend;
            var key = $"dividend:{dividend.Reference}";
            var holders = HeldBefore(holdings, ticker, day.AddDays(1));
            var total = holders.Sum(static holder => holder.Held);

            var shares = holders.Count == 0
                ? [new Share(PieId: null, Stock: null, dividend.Amount)]
                : holders.ConvertAll(holder => new Share(holder.PieId, StockOf(holder.PieId, ticker, input), Math.Round(dividend.Amount * holder.Held / total, CashDecimals, MidpointRounding.AwayFromZero)));

            var largest = shares.FindIndex(share => Math.Abs(share.Amount) == shares.Max(static other => Math.Abs(other.Amount)));

            shares[largest] = shares[largest] with { Amount = shares[largest].Amount + dividend.Amount - shares.Sum(static share => share.Amount) };

            var grosses = Grosses(kind == TransactionKind.Dividend ? dividend.GrossOrDefault() : null, holders, total, largest);

            foreach (var ((pieId, stock, amount), gross) in shares.Zip(grosses))
            {
                transactions.Add(new PlannedTransaction(pieId, day, kind, key, ticker, key, [new PlannedEntry(Ticker: null, dividend.Currency, amount)])
                {
                    Stock = stock,
                    SubjectTicker = ticker,
                    Gross = gross,
                });
                transactions.AddRange(MoveCash(pieId, stock, toCash: true, day, key, ticker, dividend.Currency, amount));
            }
        }
    }

    /// <summary>
    /// The gross payout of each share, split in the ratio of the pieces held; the largest share takes the rounding.
    /// </summary>
    private static List<PlannedGross?> Grosses(PlannedGross? gross, List<Holder> holders, decimal total, int largest)
    {
        if (gross is null)
            return Enumerable.Repeat<PlannedGross?>(element: null, Math.Max(holders.Count, 1)).ToList();

        if (holders.Count == 0)
            return [gross];

        var amounts = holders.ConvertAll(holder => Math.Round(gross.Amount * holder.Held / total, GrossDecimals, MidpointRounding.AwayFromZero));

        amounts[largest] += gross.Amount - amounts.Sum();

        return amounts.ConvertAll(amount => (PlannedGross?)(gross with { Amount = amount }));
    }

    /// <summary>
    /// The deposits with a part of a unit and without a fee in their minute; each may correct the tax withheld.
    /// </summary>
    public static IEnumerable<Trading212CashTransaction> FractionalDeposits(IReadOnlyList<Trading212CashTransaction> transactions, IReadOnlyList<Trading212CashTransaction> readTransactions)
    {
        var feeMinutes = readTransactions
            .Where(static transaction => string.Equals(transaction.Type, "FEE", StringComparison.Ordinal))
            .Select(static transaction => Minute(transaction.DateTime))
            .ToHashSet();

        return transactions.Where(item => string.Equals(item.Type, "DEPOSIT", StringComparison.Ordinal)
            && !feeMinutes.Contains(Minute(item.DateTime))
            && decimal.Truncate(item.Amount) != item.Amount);
    }

    /// <summary>
    /// A fractional deposit without a fee corrects the tax withheld from dividends, unless it is above the tax withheld
    /// so far.
    /// </summary>
    private static void BookCash(Trading212BookingInput input, List<PlannedTransaction> transactions, Notes notes)
    {
        var fractional = FractionalDeposits(input.Transactions, input.ReadTransactions).ToHashSet();
        var withheld = new Trading212WithheldTax(input.StoredPayouts.Concat(Payouts(input.Dividends)), input.CzkRate);

        foreach (var item in input.Transactions.OrderBy(static transaction => transaction.DateTime))
        {
            var day = PragueCalendar.Day(item.DateTime);
            var taxCorrection = fractional.Contains(item) && CorrectsTax(item, day, withheld, notes);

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
                notes.Unstored.Add(new Trading212Unstored($"transaction:{item.Reference}", string.Create(CultureInfo.InvariantCulture, $"Pohyb {item.Type} {day:yyyy-MM-dd} se neukládá")));

                continue;
            }

            var key = $"transaction:{item.Reference}";
            var note = known == TransactionKind.Dividend ? "Úprava srážkové daně" : item.Type;

            // A correction pays back tax, so nothing of it is gross.
            var gross = known == TransactionKind.Dividend ? new PlannedGross(0, item.Currency) : null;

            transactions.Add(new PlannedTransaction(PieId: null, day, known, key, note, key, [new PlannedEntry(Ticker: null, item.Currency, item.Amount)]) { Gross = gross });
        }
    }

    private static bool CorrectsTax(Trading212CashTransaction item, DateOnly day, Trading212WithheldTax withheld, Notes notes)
    {
        var covered = withheld.Covers(item.Amount, item.Currency, day);

        if (covered == false)
            return false;

        var warning = string.Create(CultureInfo.InvariantCulture, $"Vklad {item.Amount:0.##########} {item.Currency} {day:yyyy-MM-dd} je zapsán jako úprava srážkové daně");

        notes.Warnings.Add(covered is null ? $"{warning}; sraženou daň nejde ověřit" : warning);
        withheld.Add(new Trading212Payout(day, item.Amount, item.Currency, Gross: 0, item.Currency));

        return true;
    }

    private static IEnumerable<Trading212Payout> Payouts(IReadOnlyList<Trading212Dividend> dividends)
    {
        return dividends.Where(static dividend => !IsCapitalReturn(dividend)).Select(static dividend =>
        {
            var gross = dividend.GrossOrDefault();

            return new Trading212Payout(PragueCalendar.Day(dividend.PaidOn), dividend.Amount, dividend.Currency, gross?.Amount, gross?.Currency);
        });
    }

    private static bool IsCapitalReturn(Trading212Dividend dividend)
    {
        return dividend.Type.Contains("RETURN_OF_CAPITAL", StringComparison.Ordinal);
    }

    /// <summary>
    /// The stock whose portfolio takes a transaction outside Pies; none where the cash portfolio holds the stock.
    /// </summary>
    private static string? StockOf(long? pieId, string ticker, Trading212BookingInput input)
    {
        return pieId is null && !input.CashHeld.Contains(ticker) ? ticker : null;
    }

    /// <summary>
    /// The paired transfer of the cash of a Pie's or a stock's portfolio: from the cash portfolio into it, or back; none
    /// in the cash portfolio.
    /// </summary>
    private static List<PlannedTransaction> MoveCash(long? pieId, string? stock, bool toCash, DateOnly day, string key, string note, string currency, decimal amount)
    {
        if (pieId is null && stock is null)
            return [];

        // A payout shared by Pies moves cash from each of them.
        var cashKey = pieId is null ? $"{key}:cash:{stock}" : string.Create(CultureInfo.InvariantCulture, $"{key}:cash:{pieId}");
        var transferOut = new PlannedTransaction(toCash ? pieId : null, day, TransactionKind.TransferOut, cashKey, note, key, [new PlannedEntry(Ticker: null, currency, -amount)])
        { Stock = toCash ? stock : null };
        var transferIn = new PlannedTransaction(toCash ? null : pieId, day, TransactionKind.TransferIn, cashKey, note, key, [new PlannedEntry(Ticker: null, currency, amount)])
        {
            Stock = toCash ? null : stock,
            TransferOut = transferOut,
        };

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
    /// The Pies created before the group.
    /// </summary>
    private static List<Trading212PieComposition> CreatedBefore(IReadOnlyList<Trading212PieComposition> pies, DateTimeOffset moment)
    {
        return pies.Where(pie => pie.Created is not { } created || created <= moment).ToList();
    }

    /// <summary>
    /// The Pies holding the most of the group's instruments, at least half of them; more than one is a tie.
    /// </summary>
    private static List<long> GroupPies(OrderGroup group)
    {
        var tickers = group.Items
            .Select(static item => item.Order.Instrument.Ticker)
            .ToHashSet(StringComparer.Ordinal);

        var counts = group.Pies
            .Select(pie => new PieCount(pie.Id, tickers.Count(pie.Tickers.Contains)))
            .Where(static pie => pie.Count > 0)
            .ToList();

        if (counts.Count == 0)
            return [];

        var best = counts.Max(static pie => pie.Count);

        return best * 2 >= tickers.Count
            ? counts.Where(pie => pie.Count == best).Select(static pie => pie.PieId).ToList()
            : [];
    }

    /// <summary>
    /// The Pie of each fill that a tie decides, where exactly one placement of the fills sharing the tied Pies leaves
    /// every one of them with the pieces the source reports.
    /// </summary>
    private static Dictionary<long, long?> ResolveTies(Ties ties)
    {
        var decisions = Decisions(ties);
        var fit = new Fit(ties, decisions, decisions.Where(static decision => decision.Item is not null).Select(static decision => decision.Item!.Fill!.Id).ToHashSet());
        var placed = new Dictionary<long, long?>();

        foreach (var component in Components(decisions))
        {
            foreach (var fill in FitTies(fit, component) ?? [])
                placed[fill.FillId] = fill.PieId;
        }

        return placed;
    }

    /// <summary>
    /// A tied group chooses among its Pies; a fill whose instrument no Pie of its group holds and more than one Pie
    /// created before it does chooses among those.
    /// </summary>
    private static List<Decision> Decisions(Ties ties)
    {
        var decisions = new List<Decision>();

        for (var index = 0; index < ties.Groups.Count; index++)
        {
            var candidates = ties.Candidates[index];

            if (candidates.Count > 1)
                decisions.Add(new Decision(index, Item: null, candidates));

            foreach (var item in ties.Groups[index].Items)
            {
                var holders = ties.Groups[index].Pies
                    .Where(pie => pie.Tickers.Contains(item.Order.Instrument.Ticker))
                    .Select(static pie => pie.Id)
                    .ToList();

                if (holders.Count > 1 && !candidates.Exists(holders.Contains))
                    decisions.Add(new Decision(index, item, holders));
            }
        }

        return decisions;
    }

    /// <summary>
    /// The decisions, joined where their Pies overlap.
    /// </summary>
    private static List<List<int>> Components(List<Decision> decisions)
    {
        var components = new List<List<int>>();
        var componentPies = new List<HashSet<long>>();

        for (var index = 0; index < decisions.Count; index++)
        {
            List<int> merged = [index];
            var pies = decisions[index].Candidates.ToHashSet();

            for (var other = components.Count - 1; other >= 0; other--)
            {
                if (!componentPies[other].Overlaps(pies))
                    continue;

                merged.AddRange(components[other]);
                pies.UnionWith(componentPies[other]);
                components.RemoveAt(other);
                componentPies.RemoveAt(other);
            }

            components.Add(merged);
            componentPies.Add(pies);
        }

        return components;
    }

    /// <summary>
    /// The only placement of the component's fills that leaves its Pies with the pieces the source reports; none when
    /// no placement or more than one fits, or there are too many to try.
    /// </summary>
    private static List<PlacedFill>? FitTies(Fit fit, List<int> component)
    {
        var tiedPies = component
            .SelectMany(index => fit.Decisions[index].Candidates)
            .ToHashSet();

        var pies = fit.Ties.Input.Pies
            .Where(pie => tiedPies.Contains(pie.Id))
            .ToList();

        var combinations = component.Aggregate(1L, (product, index) => product * fit.Decisions[index].Candidates.Count);

        if (combinations > MaxCombinations || pies.Exists(static pie => pie.Owned is null))
            return null;

        var fixedPieces = FixedPieces(fit, component, tiedPies);
        List<PlacedFill>? found = null;

        for (var combination = 0L; combination < combinations; combination++)
        {
            var placed = Place(fit, component, combination);
            var cells = new Dictionary<PieTicker, decimal>(fixedPieces);

            foreach (var fill in placed.Where(fill => fill.PieId is { } pieId && tiedPies.Contains(pieId)))
                Add(cells, new PieTicker(fill.PieId!.Value, fill.Ticker), fill.Pieces);

            if (!Fits(cells, pies))
                continue;

            // Choices that place every fill alike are one placement.
            if (found?.SequenceEqual(placed) == false)
                return null;

            found = placed;
        }

        return found;
    }

    /// <summary>
    /// Where the fills of the component go under the choice the combination numbers, one digit per decision.
    /// </summary>
    private static List<PlacedFill> Place(Fit fit, List<int> component, long combination)
    {
        var placed = new List<PlacedFill>();
        var rest = combination;

        foreach (var decision in component.Select(index => fit.Decisions[index]))
        {
            var pieId = decision.Candidates[(int)(rest % decision.Candidates.Count)];
            var group = fit.Ties.Groups[decision.GroupIndex];

            rest /= decision.Candidates.Count;

            if (decision.Item is { } item)
            {
                placed.AddRange(Placed(fit.Ties.Input, item, pieId));

                continue;
            }

            foreach (var groupItem in group.Items.Where(groupItem => !fit.DecidedFills.Contains(groupItem.Fill!.Id)))
                placed.AddRange(Placed(fit.Ties.Input, groupItem, PieOf(groupItem.Order.Instrument.Ticker, pieId, group.Pies)));
        }

        return placed;
    }

    /// <summary>
    /// The pieces of the component's Pies that no choice in the component changes: stored, and traded by fills no
    /// decision of the component places.
    /// </summary>
    private static Dictionary<PieTicker, decimal> FixedPieces(Fit fit, List<int> component, HashSet<long> tiedPies)
    {
        var ties = fit.Ties;
        var cells = new Dictionary<PieTicker, decimal>();

        var decidedGroups = component
            .Select(index => fit.Decisions[index])
            .Where(static decision => decision.Item is null)
            .Select(static decision => decision.GroupIndex)
            .ToHashSet();

        foreach (var holding in ties.Holdings.Where(holding => holding.PieId is { } pieId && tiedPies.Contains(pieId)))
            Add(cells, new PieTicker(holding.PieId!.Value, holding.Ticker), holding.Quantity * SplitFactor(ties.Input.Splits, holding.Ticker, holding.Day));

        for (var index = 0; index < ties.Groups.Count; index++)
        {
            if (decidedGroups.Contains(index))
                continue;

            var group = ties.Groups[index];

            // A group tied among other Pies keeps the instruments those Pies hold away from these.
            long? groupPie = ties.Candidates[index] switch
            {
                [] => null,
                var pies => pies[0],
            };

            var fills = group.Items
                .Where(item => !fit.DecidedFills.Contains(item.Fill!.Id))
                .SelectMany(item => Placed(ties.Input, item, PieOf(item.Order.Instrument.Ticker, groupPie, group.Pies)));

            foreach (var fill in fills.Where(fill => fill.PieId is { } pieId && tiedPies.Contains(pieId)))
                Add(cells, new PieTicker(fill.PieId!.Value, fill.Ticker), fill.Pieces);
        }

        return cells;
    }

    /// <summary>
    /// The fill in the Pie with its pieces after the splits not booked before; none for a fill not booked.
    /// </summary>
    private static List<PlacedFill> Placed(Trading212BookingInput input, Trading212OrderItem item, long? pieId)
    {
        var ticker = item.Order.Instrument.Ticker;

        return Pieces(item, input.Unsupported) is { } pieces
            ? [new PlacedFill(item.Fill!.Id, ticker, pieces * SplitFactor(input.Splits, ticker, PragueCalendar.Day(item.Fill.FilledAt)), pieId)]
            : [];
    }

    private static void Add(Dictionary<PieTicker, decimal> cells, PieTicker cell, decimal pieces)
    {
        cells[cell] = cells.GetValueOrDefault(cell) + pieces;
    }

    /// <summary>
    /// What a piece held on the day becomes through the splits not booked before.
    /// </summary>
    private static decimal SplitFactor(IReadOnlyList<Trading212Split> splits, string ticker, DateOnly day)
    {
        return splits
            .Where(split => string.Equals(split.Ticker, ticker, StringComparison.Ordinal) && day < split.Day)
            .Aggregate(1m, static (factor, split) => factor * split.Ratio);
    }

    private static bool Fits(Dictionary<PieTicker, decimal> cells, List<Trading212PieComposition> pies)
    {
        foreach (var pie in pies)
        {
            var owned = pie.Owned!;

            var tickers = owned.Keys.Concat(cells.Keys
                .Where(cell => cell.PieId == pie.Id)
                .Select(static cell => cell.Ticker));

            if (tickers.Any(ticker => Math.Abs(cells.GetValueOrDefault(new PieTicker(pie.Id, ticker)) - owned.GetValueOrDefault(ticker)) > PieceTolerance))
                return false;
        }

        return true;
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
        return holdings
            .Where(holding => string.Equals(holding.Ticker, ticker, StringComparison.Ordinal) && holding.Day < day)
            .GroupBy(static holding => holding.PieId)
            .Select(static group => new Holder(group.Key, group.Sum(static holding => holding.Quantity)))
            .Where(static holder => holder.Held > 0)
            .OrderBy(static holder => holder.PieId ?? -1)
            .ToList();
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
    private sealed record Share(long? PieId, string? Stock, decimal Amount);

    /// <summary>
    /// Fills close in time and the Pies created before them.
    /// </summary>
    private sealed record OrderGroup(List<Trading212OrderItem> Items, List<Trading212PieComposition> Pies);

    /// <summary>
    /// The warnings of the run and the items not stored.
    /// </summary>
    private sealed record Notes(List<string> Warnings, List<Trading212Unstored> Unstored);

    private sealed record PieCount(long PieId, int Count);

    private sealed record PieTicker(long PieId, string Ticker);

    /// <summary>
    /// The Pies a tied group, or a fill on its own, may belong to.
    /// </summary>
    private sealed record Decision(int GroupIndex, Trading212OrderItem? Item, List<long> Candidates);

    /// <summary>
    /// The decisions and the fills that decide on their own.
    /// </summary>
    private sealed record Fit(Ties Ties, List<Decision> Decisions, HashSet<long> DecidedFills);

    private sealed record PlacedFill(long FillId, string Ticker, decimal Pieces, long? PieId);

    /// <summary>
    /// The groups, the Pies each could belong to, and what decides between them.
    /// </summary>
    private sealed record Ties(List<OrderGroup> Groups, List<List<long>> Candidates, Trading212BookingInput Input, List<Trading212Holding> Holdings);
}
