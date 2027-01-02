using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trading212;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212BookingTests
{
    private const long Growth = 1;

    private const long Income = 2;

    private static readonly Trading212PieComposition[] Pies =
    [
        new(Growth, new HashSet<string>(StringComparer.Ordinal) { "AAA_US_EQ", "BBB_US_EQ", "SHARED_US_EQ" }),
        new(Income, new HashSet<string>(StringComparer.Ordinal) { "CCC_US_EQ", "DDD_US_EQ", "SHARED_US_EQ" }),
    ];

    [Test]
    public void ABuyInAPieMovesItsCashFromOutsidePiesAndASaleMovesItBack()
    {
        var result = Book(orders: [Fill(1, "AAA_US_EQ", "BUY", "2026-03-10T10:00:00Z", 2, 100), Fill(2, "AAA_US_EQ", "SELL", "2026-03-12T10:00:00Z", -1, 60)]);

        (long?, TransactionKind, decimal)[] expected =
        [
            (null, TransactionKind.TransferOut, -100m),
            (Growth, TransactionKind.TransferIn, 100m),
            (Growth, TransactionKind.Buy, -100m),
            (Growth, TransactionKind.Sell, 60m),
            (Growth, TransactionKind.TransferOut, -60m),
            (null, TransactionKind.TransferIn, 60m),
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Transactions.Select(static transaction => (transaction.PieId, transaction.Kind, transaction.Entries[0].Quantity)), Is.EqualTo(expected));
            Assert.That(result.Transactions[1].TransferOut, Is.SameAs(result.Transactions[0]));
            Assert.That(result.Transactions[3].Entries[1].Quantity, Is.EqualTo(-1m), "a sale takes pieces whatever sign the source gives");
            Assert.That(result.Warnings, Is.Empty);
        }
    }

    [Test]
    public void AnInstrumentInTwoPiesFollowsThePieOfItsGroup()
    {
        Trading212OrderItem[] orders =
        [
            Fill(1, "AAA_US_EQ", "BUY", "2026-03-10T10:00:00Z", 1, 10),
            Fill(2, "BBB_US_EQ", "BUY", "2026-03-10T10:04:00Z", 1, 10),
            Fill(3, "SHARED_US_EQ", "BUY", "2026-03-10T10:08:00Z", 1, 10),
            Fill(4, "CCC_US_EQ", "BUY", "2026-03-10T10:30:00Z", 1, 10),
            Fill(5, "SHARED_US_EQ", "BUY", "2026-03-10T10:31:00Z", 1, 10),
        ];

        var result = Book(orders);

        Assert.That(Trades(result), Is.EqualTo([("AAA_US_EQ", (long?)Growth), ("BBB_US_EQ", Growth), ("SHARED_US_EQ", Growth), ("CCC_US_EQ", Income), ("SHARED_US_EQ", Income)]));
    }

    [Test]
    public void AnInstrumentOfAGroupWithoutAPieGoesToItsOnlyPieOrToItsStock()
    {
        Trading212OrderItem[] orders =
        [
            Fill(1, "AAA_US_EQ", "BUY", "2026-03-10T10:00:00Z", 1, 10),
            Fill(2, "CCC_US_EQ", "BUY", "2026-03-10T10:01:00Z", 1, 10),
            Fill(3, "SHARED_US_EQ", "BUY", "2026-03-10T10:02:00Z", 1, 10),
            Fill(4, "ZZZ_US_EQ", "BUY", "2026-03-11T10:00:00Z", 1, 10),
        ];

        var result = Book(orders);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Trades(result), Is.EqualTo([("AAA_US_EQ", (long?)Growth), ("CCC_US_EQ", Income), ("SHARED_US_EQ", null), ("ZZZ_US_EQ", null)]));
            Assert.That(
                result.Transactions.Where(static transaction => transaction.Kind == TransactionKind.Buy).Select(static transaction => transaction.Stock),
                Is.EqualTo([null, null, "SHARED_US_EQ", "ZZZ_US_EQ"]));
            Assert.That(result.Warnings, Has.Count.EqualTo(1), "only a stock some Pie holds is a warning");
        }
    }

    [Test]
    public void AStockOutsidePiesMovesItsCashFromTheCashPortfolioAndItsDividendBack()
    {
        var result = Book(
            orders: [Fill(1, "ZZZ_US_EQ", "BUY", "2026-03-10T10:00:00Z", 2, 100)],
            dividends: [Dividend("ZZZ_US_EQ", "2026-03-20T15:00:00Z", 4)]);

        (string?, TransactionKind, decimal)[] expected =
        [
            (null, TransactionKind.TransferOut, -100m),
            ("ZZZ_US_EQ", TransactionKind.TransferIn, 100m),
            ("ZZZ_US_EQ", TransactionKind.Buy, -100m),
            ("ZZZ_US_EQ", TransactionKind.Dividend, 4m),
            ("ZZZ_US_EQ", TransactionKind.TransferOut, -4m),
            (null, TransactionKind.TransferIn, 4m),
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Transactions.Select(static transaction => (transaction.Stock, transaction.Kind, transaction.Entries[0].Quantity)), Is.EqualTo(expected));
            Assert.That(result.Transactions.Select(static transaction => transaction.PieId), Is.All.Null);
            Assert.That(result.Transactions.Select(static transaction => transaction.DedupeKey).Distinct().Count(), Is.EqualTo(4), "each cash move pairs under its own key");
        }
    }

    [Test]
    public void AStockTheCashPortfolioHoldsStaysThereWithoutCashMoves()
    {
        var result = Book(orders: [Fill(1, "ZZZ_US_EQ", "SELL", "2026-03-10T10:00:00Z", -2, 100)], cashHeld: ["ZZZ_US_EQ"]);

        Assert.That(
            result.Transactions.Select(static transaction => (transaction.PieId, transaction.Stock, transaction.Kind)),
            Is.EqualTo([((long?)null, (string?)null, TransactionKind.Sell)]));
    }

    [Test]
    public void AFillOfAnotherTypeOrInstrumentIsAWarningAndNoTransaction()
    {
        var split = Fill(1, "AAA_US_EQ", "BUY", "2026-03-10T10:00:00Z", 1, 0) with { Fill = Fill(1, "AAA_US_EQ", "BUY", "2026-03-10T10:00:00Z", 1, 0).Fill! with { Type = "STOCK_SPLIT" } };
        var result = Book(orders: [split, Fill(2, "WARRANT_US_EQ", "BUY", "2026-03-10T10:00:00Z", 1, 1)], unsupported: ["WARRANT_US_EQ"]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Transactions, Is.Empty);
            Assert.That(result.Unstored.Select(static unstored => unstored.RawKey), Is.EqualTo(["order:1", "order:2"]));
        }
    }

    [Test]
    public void ADividendIsSharedByThePiecesHeldOnItsDayAndAddsUpExactly()
    {
        Trading212Holding[] holdings =
        [
            new(Growth, "SHARED_US_EQ", new DateOnly(2026, 3, 1), 1),
            new(Income, "SHARED_US_EQ", new DateOnly(2026, 3, 1), 1),
            new(Growth, "SHARED_US_EQ", new DateOnly(2026, 3, 10), 1),
            new(Growth, "SHARED_US_EQ", new DateOnly(2026, 3, 11), 5),
        ];

        var result = Book(dividends: [Dividend("SHARED_US_EQ", "2026-03-10T15:00:00Z", 10)], holdings: holdings);
        var shares = result.Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.Dividend)
            .Select(static transaction => (transaction.PieId, transaction.Entries[0].Quantity))
            .ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shares, Is.EqualTo([((long?)Growth, 6.67m), (Income, 3.33m)]), "the pieces bought after the day of the payout do not count");
            Assert.That(result.Transactions.Count(static transaction => transaction.Kind == TransactionKind.TransferIn && transaction.PieId is null), Is.EqualTo(2));
        }
    }

    [Test]
    public void TheGrossOfADividendIsSharedInTheRatioOfTheNetAndAddsUpExactly()
    {
        Trading212Holding[] holdings = [new(Growth, "SHARED_US_EQ", new DateOnly(2026, 3, 1), 2), new(Income, "SHARED_US_EQ", new DateOnly(2026, 3, 1), 1)];
        var dividend = Dividend("SHARED_US_EQ", "2026-03-10T15:00:00Z", 10) with { GrossAmountPerShare = 0.1234567m, Quantity = 3 };

        var grosses = Book(dividends: [dividend], holdings: holdings).Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.Dividend)
            .Select(static transaction => transaction.Gross!)
            .ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(grosses.Select(static gross => gross.Amount), Is.EqualTo([0.2469131m, 0.123457m]), "the largest share takes the rounding");
            Assert.That(grosses.Select(static gross => gross.Currency), Is.All.EqualTo("USD"), "the gross is in the currency of the instrument");
        }
    }

    [Test]
    public void TheGrossOfAnInstrumentQuotedInPenceIsInPounds()
    {
        var dividend = new Trading212Dividend("ref", 1, "CZK", new DateTimeOffset(2026, 3, 10, 15, 0, 0, TimeSpan.Zero), "DIVIDEND", new Trading212Instrument("VUKE_EQ", "IE0000000002", "GBX"), 50, 2);

        Assert.That(dividend.GrossOrDefault(), Is.EqualTo(new PlannedGross(1, "GBP")));
    }

    [Test]
    public void ADividendNobodyHoldsGoesToTheCashPortfolio()
    {
        var result = Book(dividends: [Dividend("AAA_US_EQ", "2026-03-10T15:00:00Z", 4)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Transactions.Select(static transaction => (transaction.PieId, transaction.Stock, transaction.Kind)), Is.EqualTo([((long?)null, (string?)null, TransactionKind.Dividend)]));
            Assert.That(result.Transactions[0].SubjectTicker, Is.EqualTo("AAA_US_EQ"), "a dividend names the instrument it comes from");
        }
    }

    [Test]
    public void ATradesFeeIsWhatTheFillChargedInTheCurrencyOfItsCash()
    {
        Trading212Tax[] taxes = [new("CURRENCY_CONVERSION_FEE", "CZK", -1.5m), new("FINRA_FEE", "CZK", -0.25m), new("STAMP_DUTY", "GBP", -0.1m)];
        var charged = Fill(1, "AAA_US_EQ", "BUY", "2026-03-10T10:00:00Z", 1, 100);
        charged = charged with { Fill = charged.Fill! with { WalletImpact = new Trading212WalletImpact("CZK", 100, taxes) } };

        var result = Book(orders: [charged, Fill(2, "AAA_US_EQ", "SELL", "2026-03-12T10:00:00Z", -1, 60)]);
        var fees = result.Transactions
            .Where(static transaction => transaction.Kind is TransactionKind.Buy or TransactionKind.Sell)
            .Select(static transaction => transaction.Fee);

        Assert.That(fees, Is.EqualTo(new decimal?[] { 1.75m, null }));
    }

    [Test]
    public void ASplitAddsToEveryPortfolioHoldingTheInstrument()
    {
        Trading212Holding[] holdings = [new(Growth, "SHARED_US_EQ", new DateOnly(2026, 3, 1), 1.5m), new(Income, "SHARED_US_EQ", new DateOnly(2026, 3, 1), 2)];

        var result = Book(holdings: holdings, splits: [new Trading212Split("SHARED_US_EQ", new DateOnly(2026, 3, 5), 3)]);

        Assert.That(
            result.Transactions.Select(static transaction => (transaction.PieId, transaction.Kind, transaction.Entries[0].Quantity)),
            Is.EqualTo([((long?)Growth, TransactionKind.StockSplit, 3m), (Income, TransactionKind.StockSplit, 4m)]));
    }

    [Test]
    public void CashMovesKeepTheirSignAndATaxCorrectionIsADividend()
    {
        Trading212CashTransaction[] transactions =
        [
            Cash("a", "DEPOSIT", 1000, "2026-03-10T10:00:10Z"),
            Cash("b", "FEE", -7, "2026-03-10T10:00:40Z"),
            Cash("c", "DEPOSIT", 12.34m, "2026-03-11T10:00:00Z"),
            Cash("d", "INTEREST_ON_FREE_CASH", 0.5m, "2026-03-11T23:30:00Z"),
            Cash("e", "TRANSFER", -200, "2026-03-12T10:00:00Z"),
            Cash("f", "WITHDRAW", -300, "2026-03-12T11:00:00Z"),
            Cash("g", "SOMETHING_NEW", 1, "2026-03-12T12:00:00Z"),
        ];

        var result = Book(transactions: transactions, stored: [new Trading212Payout(new DateOnly(2026, 3, 1), 80, "CZK", 100, "CZK")]);

        (TransactionKind, DateOnly, decimal)[] expected =
        [
            (TransactionKind.Deposit, new DateOnly(2026, 3, 10), 1000m),
            (TransactionKind.Fee, new DateOnly(2026, 3, 10), -7m),
            (TransactionKind.Dividend, new DateOnly(2026, 3, 11), 12.34m),
            (TransactionKind.Interest, new DateOnly(2026, 3, 12), 0.5m),
            (TransactionKind.Withdrawal, new DateOnly(2026, 3, 12), -200m),
            (TransactionKind.Withdrawal, new DateOnly(2026, 3, 12), -300m),
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Transactions.Select(static transaction => (transaction.Kind, transaction.Day, transaction.Entries[0].Quantity)), Is.EqualTo(expected), "23:30 UTC is the next day in Prague");
            Assert.That(result.Unstored, Has.Count.EqualTo(1));
            Assert.That(result.Transactions[2].Gross, Is.EqualTo(new PlannedGross(0, "CZK")), "a correction of the tax pays nothing gross");
        }
    }

    [Test]
    public void AFractionalDepositAboveTheTaxWithheldSoFarIsADeposit()
    {
        // 1 USD withheld at 20 CZK before the deposits, and 2 USD only after them.
        Trading212Payout[] stored =
        [
            new(new DateOnly(2026, 3, 1), 80, "CZK", 5, "USD"),
            new(new DateOnly(2026, 4, 1), 60, "CZK", 5, "USD"),
        ];
        Trading212CashTransaction[] transactions =
        [
            Cash("a", "DEPOSIT", 2500.5m, "2026-03-10T10:00:00Z"),
            Cash("b", "DEPOSIT", 15.5m, "2026-03-11T10:00:00Z"),
            Cash("c", "DEPOSIT", 15.5m, "2026-03-12T10:00:00Z"),
        ];

        var result = Book(transactions: transactions, stored: stored);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                result.Transactions.Select(static transaction => transaction.Kind),
                Is.EqualTo([TransactionKind.Deposit, TransactionKind.Dividend, TransactionKind.Deposit]),
                "a correction takes from the withheld tax what it paid back");
            Assert.That(result.Warnings, Is.EqualTo(["Vklad 15.5 CZK 2026-03-11 je zapsán jako úprava srážkové daně"]));
        }
    }

    [Test]
    public void AFractionalDepositWhoseWithheldTaxHasNoRateCorrectsTheTaxAndSaysSo()
    {
        var result = Book(
            transactions: [Cash("a", "DEPOSIT", 2500.5m, "2026-03-10T10:00:00Z")],
            stored: [new Trading212Payout(new DateOnly(2026, 3, 1), 80, "CZK", 5, "USD")],
            foreignRate: null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Transactions.Single().Kind, Is.EqualTo(TransactionKind.Dividend));
            Assert.That(result.Warnings.Single(), Does.EndWith("sraženou daň nejde ověřit"));
        }
    }

    [TestCase("109.5", TransactionKind.Dividend)]
    [TestCase("110.5", TransactionKind.Deposit)]
    public void ARefundMayExceedTheWithheldTaxByATenth(decimal amount, TransactionKind kind)
    {
        var result = Book(
            transactions: [Cash("a", "DEPOSIT", amount, "2026-03-10T10:00:00Z")],
            stored: [new Trading212Payout(new DateOnly(2026, 3, 1), 400, "CZK", 500, "CZK")]);

        Assert.That(result.Transactions.Single().Kind, Is.EqualTo(kind));
    }

    [Test]
    public void AStoredCorrectionAboveTheWithheldTaxTakesNothingFromIt()
    {
        Trading212Payout[] stored =
        [
            new(new DateOnly(2026, 3, 1), 80, "CZK", 100, "CZK"),
            new(new DateOnly(2026, 3, 2), 2500.5m, "CZK", 0, "CZK"),
        ];

        var result = Book(transactions: [Cash("a", "DEPOSIT", 15.5m, "2026-03-10T10:00:00Z")], stored: stored);

        Assert.That(result.Transactions.Single().Kind, Is.EqualTo(TransactionKind.Dividend), "the refund is within the tax withheld");
    }

    [Test]
    public void ADividendWithoutAGrossAmountLeavesTheWithheldTaxUnknownAndAReturnOfCapitalHasNone()
    {
        var instrument = new Trading212Instrument("SHARED_US_EQ", "US0000000001", "USD");
        var day = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);
        Trading212CashTransaction[] transactions = [Cash("a", "DEPOSIT", 2500.5m, "2026-03-10T10:00:00Z")];

        var unknown = Book(dividends: [new Trading212Dividend("v1", 20, "CZK", day, "DIVIDEND", instrument)], transactions: transactions);
        var returned = Book(dividends: [new Trading212Dividend("v2", 20, "CZK", day, "RETURN_OF_CAPITAL", instrument)], transactions: transactions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(unknown.Transactions[^1].Kind, Is.EqualTo(TransactionKind.Dividend));
            Assert.That(unknown.Warnings.Single(), Does.EndWith("sraženou daň nejde ověřit"));
            Assert.That(returned.Transactions[^1].Kind, Is.EqualTo(TransactionKind.Deposit), "a return of capital has no tax withheld");
        }
    }

    [Test]
    public void PiesOfOneCompositionTakeTheGroupsThatFitTheirCreationAndPieces()
    {
        var pies = TwinPies(olderOwns: 4, newerOwns: 2);

        var result = Book(orders: TwinOrders(laterPieces: 3), pies: pies);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Trades(result).ConvertAll(static trade => trade.PieId), Is.EqualTo(new long?[] { 3, 4, 3 }), "a group before the newer Pie belongs to the older one");
            Assert.That(result.Warnings, Is.Empty);
        }
    }

    [Test]
    public void PiesOfOneCompositionWithMoreThanOneFitLeaveTheGroupsOutsidePies()
    {
        var pies = TwinPies(olderOwns: 3, newerOwns: 2);

        var result = Book(orders: TwinOrders(laterPieces: 2), pies: pies);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Trades(result).ConvertAll(static trade => trade.PieId), Is.EqualTo(new long?[] { 3, null, null }));
            Assert.That(result.Warnings, Has.Count.EqualTo(2));
        }
    }

    [Test]
    public void AFillOutsideItsGroupsPieGoesToTheTwinThatFitsItsPieces()
    {
        var core = new Trading212PieComposition(5, new HashSet<string>(StringComparer.Ordinal) { "CORE_EQ", "MORE_EQ" }, Owned: new Dictionary<string, decimal>(StringComparer.Ordinal) { ["CORE_EQ"] = 1, ["MORE_EQ"] = 1 });

        Trading212OrderItem[] orders =
        [
            Fill(1, "ETF_EQ", "BUY", "2026-02-10T10:00:00Z", 1, 10),
            Fill(2, "CORE_EQ", "BUY", "2026-03-10T10:00:00Z", 1, 10),
            Fill(3, "MORE_EQ", "BUY", "2026-03-10T10:01:00Z", 1, 10),
            Fill(4, "ETF_EQ", "BUY", "2026-03-10T10:02:00Z", 2, 20),
        ];

        var result = Book(orders: orders, pies: [.. TwinPies(olderOwns: 1, newerOwns: 2), core]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Trades(result).ConvertAll(static trade => trade.PieId), Is.EqualTo(new long?[] { 3, 5, 5, 4 }));
            Assert.That(result.Warnings, Is.Empty);
        }
    }

    private static Trading212BookingResult Book(
        IReadOnlyList<Trading212OrderItem>? orders = null,
        IReadOnlyList<Trading212Dividend>? dividends = null,
        IReadOnlyList<Trading212CashTransaction>? transactions = null,
        IReadOnlyList<Trading212Holding>? holdings = null,
        IReadOnlyList<Trading212Split>? splits = null,
        IReadOnlyList<string>? unsupported = null,
        IReadOnlyList<Trading212PieComposition>? pies = null,
        IReadOnlyList<string>? cashHeld = null,
        IReadOnlyList<Trading212Payout>? stored = null,
        decimal? foreignRate = 20)
    {
        return Trading212Booking.Book(new Trading212BookingInput(
            orders ?? [],
            dividends ?? [],
            transactions ?? [],
            transactions ?? [],
            pies ?? Pies,
            holdings ?? [],
            splits ?? [],
            (unsupported ?? []).ToHashSet(StringComparer.Ordinal),
            (cashHeld ?? []).ToHashSet(StringComparer.Ordinal),
            stored ?? [],
            (currency, _) => string.Equals(currency, "CZK", StringComparison.Ordinal) ? 1 : foreignRate));
    }

    private static Trading212PieComposition[] TwinPies(decimal olderOwns, decimal newerOwns)
    {
        var tickers = new HashSet<string>(StringComparer.Ordinal) { "ETF_EQ" };

        return
        [
            new Trading212PieComposition(3, tickers, new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), new Dictionary<string, decimal>(StringComparer.Ordinal) { ["ETF_EQ"] = olderOwns }),
            new Trading212PieComposition(4, tickers, new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero), new Dictionary<string, decimal>(StringComparer.Ordinal) { ["ETF_EQ"] = newerOwns }),
        ];
    }

    private static Trading212OrderItem[] TwinOrders(decimal laterPieces)
    {
        return
        [
            Fill(1, "ETF_EQ", "BUY", "2026-02-10T10:00:00Z", 1, 10),
            Fill(2, "ETF_EQ", "BUY", "2026-03-10T10:00:00Z", 2, 20),
            Fill(3, "ETF_EQ", "BUY", "2026-03-20T10:00:00Z", laterPieces, 30),
        ];
    }

    private static List<(string Ticker, long? PieId)> Trades(Trading212BookingResult result)
    {
        return result.Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.Buy)
            .Select(static transaction => (transaction.Note, transaction.PieId))
            .ToList();
    }

    private static Trading212OrderItem Fill(long fillId, string ticker, string side, string filledAt, decimal quantity, decimal netValue)
    {
        var instrument = new Trading212Instrument(ticker, "US0000000001", "USD");

        return new Trading212OrderItem(
            new Trading212Order(fillId, side, instrument),
            new Trading212Fill(fillId, DateTimeOffset.Parse(filledAt, CultureInfo.InvariantCulture), quantity, "TRADE", new Trading212WalletImpact("CZK", netValue)));
    }

    private static Trading212Dividend Dividend(string ticker, string paidOn, decimal amount)
    {
        return new Trading212Dividend("ref-" + ticker, amount, "CZK", DateTimeOffset.Parse(paidOn, CultureInfo.InvariantCulture), "DIVIDEND", new Trading212Instrument(ticker, "US0000000001", "USD"));
    }

    private static Trading212CashTransaction Cash(string reference, string type, decimal amount, string dateTime)
    {
        return new Trading212CashTransaction(reference, type, amount, "CZK", DateTimeOffset.Parse(dateTime, CultureInfo.InvariantCulture));
    }
}
