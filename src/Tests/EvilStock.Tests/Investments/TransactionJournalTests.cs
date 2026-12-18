using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class TransactionJournalTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid OtherCoin = Guid.CreateVersion7();

    private static readonly Guid Account = Guid.CreateVersion7();

    private static readonly Guid Pie = Guid.CreateVersion7();

    private static readonly Guid Wallet = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Fund, AssetKind.Fund, Czk, "FUND"),
        new(Coin, AssetKind.Crypto, Czk, "COIN"),
        new(OtherCoin, AssetKind.Crypto, Czk, "OTHER"),
    ];

    private static readonly HistoryPrice[] Prices = [Price(Fund, 100), Price(Coin, 1000), Price(OtherCoin, 50)];

    [Test]
    public void ACashMoveAroundATradeIsLeftOutAndAPairedTransferIsOneRow()
    {
        var move = Paired(Transaction(Account, TransactionKind.TransferOut, (Czk, -200)), Transaction(Pie, TransactionKind.TransferIn, (Czk, 200)));
        var transfer = Paired(Transaction(Account, TransactionKind.TransferOut, (Fund, -1)), Transaction(Wallet, TransactionKind.TransferIn, (Fund, 1)));

        HistoryTransaction[] transactions =
        [
            Transaction(Account, TransactionKind.Deposit, (Czk, 500)),
            Transaction(Account, TransactionKind.Buy, (Czk, -100), (Fund, 1)),
            .. move,
            Transaction(Pie, TransactionKind.Buy, (Czk, -200), (Fund, 2)),
            .. transfer,
        ];

        var rows = Calculate(transactions, [Wallet, Pie]);

        Assert.That(
            rows.Select(static row => (row.Kind, row.PortfolioId, row.OtherPortfolioId, row.AssetId, row.Quantity, row.Amount)),
            Is.EqualTo([
                (JournalKind.Transfer, Account, (Guid?)Wallet, (Guid?)Fund, (decimal?)1m, 100m),
                (JournalKind.Buy, Pie, null, Fund, 2m, -200m),
            ]),
            "the newest first; a transfer into the selection is its row; the cash the buy took is no row");
    }

    [Test]
    public void APaidCoinIsABuyACoinForAnotherAnExchangeAndAnUnpairedTransferInADeposit()
    {
        var payment = Paired(Transaction(Wallet, TransactionKind.TransferOut, (Czk, -2000)), Transaction(Wallet, TransactionKind.TransferIn, (Coin, 2)));
        var exchange = Paired(Transaction(Wallet, TransactionKind.TransferOut, (Coin, -1)), Transaction(Wallet, TransactionKind.TransferIn, (OtherCoin, 20)));

        var rows = Calculate([Transaction(Wallet, TransactionKind.Deposit, (Czk, 2000)), .. payment, .. exchange, Transaction(Wallet, TransactionKind.TransferIn, (OtherCoin, 4))], [Wallet]);

        Assert.That(
            rows.Select(static row => (row.Kind, row.AssetId, row.Quantity, row.GivenAssetId, row.CurrencyAmount, row.Amount)),
            Is.EquivalentTo([
                (JournalKind.Deposit, (Guid?)OtherCoin, (decimal?)4m, (Guid?)null, (decimal?)null, 200m),
                (JournalKind.Exchange, OtherCoin, 20m, Coin, null, 1000m),
                (JournalKind.Buy, Coin, 2m, null, -2000m, -2000m),
                (JournalKind.Deposit, Czk, null, null, 2000m, 2000m),
            ]));
    }

    [Test]
    public void TheCashOfAPayoutMovedOutOfAPieIsLeftOutButACashMoveOfAnotherDayIsNot()
    {
        var nextDay = new DateOnly(2026, 1, 6);
        var payoutMove = Paired(Transaction(Pie, TransactionKind.TransferOut, (Czk, -12)), Transaction(Account, TransactionKind.TransferIn, (Czk, 12)));
        var laterMove = Paired(Transaction(Pie, TransactionKind.TransferOut, (Czk, -12)), Transaction(Account, TransactionKind.TransferIn, (Czk, 12)));

        HistoryTransaction[] transactions =
        [
            Transaction(Pie, TransactionKind.Dividend, (Czk, 12)),
            .. payoutMove,
            .. laterMove.Select(transaction => transaction with { Day = nextDay }),
        ];

        var rows = Calculate(transactions, [Account, Pie]);

        Assert.That(
            rows.Select(static row => (row.Kind, row.Day)),
            Is.EqualTo([(JournalKind.Transfer, nextDay), (JournalKind.Dividend, new DateOnly(2026, 1, 5))]),
            "a platform's move matches a payout of the same day only");
    }

    [Test]
    public void AnExchangeThatReceivesNoPieceNamesWhatItGave()
    {
        var rows = Calculate([Transaction(Wallet, TransactionKind.Deposit, (Coin, 1)), Transaction(Wallet, TransactionKind.Exchange, (Coin, -1), (Czk, 1000))], [Wallet]);
        var exchange = rows.Single(static row => row.Kind == JournalKind.Exchange);

        Assert.That((exchange.AssetId, exchange.GivenAssetId, exchange.GivenQuantity, exchange.Amount), Is.EqualTo(((Guid?)Czk, (Guid?)Coin, (decimal?)1m, 1000m)));
    }

    [Test]
    public void TheRowsOfADayJoinAndTheSummaryTotalsThem()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Account, TransactionKind.Deposit, (Czk, 1000)),
            Transaction(Account, TransactionKind.Buy, (Czk, -100), (Fund, 1)) with { Fee = 1 },
            Transaction(Account, TransactionKind.Buy, (Czk, -300), (Fund, 3)) with { Fee = 2 },
            Transaction(Account, TransactionKind.Sell, (Fund, -2), (Czk, 260)),
            Transaction(Account, TransactionKind.Fee, (Czk, -5)),
        ];

        var rows = TransactionJournal.GroupByDay(Calculate(transactions, [Account]));
        var buy = rows.Single(static row => row.Kind == JournalKind.Buy);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((buy.Quantity, buy.Amount, buy.Fee, buy.TransactionIds.Count), Is.EqualTo(((decimal?)4m, -400m, (decimal?)3m, 2)));
            Assert.That(TransactionJournal.Summarize(rows), Is.EqualTo(new JournalSummary(Count: 4, Bought: 400, Buys: 1, Sold: 260, Sales: 1, Realized: 60, Deposits: 1000, Withdrawals: 0, Income: 0, Fees: 5)));
        }
    }

    private static IReadOnlyList<JournalRow> Calculate(HistoryTransaction[] transactions, Guid[] portfolioIds)
    {
        var lastDay = transactions.Max(static transaction => transaction.Day);

        return TransactionJournal.Calculate(Assets, Prices, transactions, portfolioIds.ToHashSet(), from: null, lastDay);
    }

    private static HistoryPrice Price(Guid assetId, decimal close)
    {
        return new HistoryPrice(assetId, new DateOnly(2026, 1, 5), close);
    }

    private static HistoryTransaction[] Paired(HistoryTransaction transferOut, HistoryTransaction transferIn)
    {
        return [transferOut, transferIn with { TransferOutTransactionId = transferOut.Id }];
    }

    private static HistoryTransaction Transaction(Guid portfolioId, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new HistoryTransaction(
            Guid.CreateVersion7(),
            portfolioId,
            new DateOnly(2026, 1, 5),
            kind,
            TransferOutTransactionId: null,
            Confirmed: false,
            entries.Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity)).ToArray());
    }
}
