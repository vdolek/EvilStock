using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class CurrencyEffectTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Usd = Guid.CreateVersion7();

    private static readonly Guid Eur = Guid.CreateVersion7();

    private static readonly Guid Stock = Guid.CreateVersion7();

    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly Guid LocalFund = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid Unpriced = Guid.CreateVersion7();

    private static readonly Guid Main = Guid.CreateVersion7();

    private static readonly Guid Second = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Usd, AssetKind.Currency, Czk, "USD"),
        new(Eur, AssetKind.Currency, Czk, "EUR"),
        new(Stock, AssetKind.Stock, Usd, "STOCK"),
        new(Fund, AssetKind.Fund, Eur, "FUND"),
        new(LocalFund, AssetKind.Fund, Czk, "LOCAL"),
        new(Coin, AssetKind.Crypto, Usd, "COIN"),
        new(Unpriced, AssetKind.Fund, Czk, "UNPRICED"),
    ];

    private static readonly HistoryPrice[] Prices =
    [
        Price(Usd, "2026-01-05", 20), Price(Usd, "2026-01-06", 22), Price(Usd, "2026-01-08", 21),
        Price(Eur, "2026-01-05", 25), Price(Eur, "2026-01-07", 24),
        Price(Stock, "2026-01-05", 100), Price(Stock, "2026-01-06", 110), Price(Stock, "2026-01-07", 60), Price(Stock, "2026-01-08", 62),
        Price(Fund, "2026-01-05", 10), Price(Fund, "2026-01-07", 11),
        Price(LocalFund, "2026-01-05", 50), Price(LocalFund, "2026-01-08", 55),
        Price(Coin, "2026-01-05", 1000), Price(Coin, "2026-01-06", 1100), Price(Coin, "2026-01-08", 900),
    ];

    [Test]
    public void AStockInDollarsSplitsItsMoveIntoPriceAtTheOldRateAndRateAtTheNewPrice()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 20000)),
            Transaction(Main, "2026-01-05", TransactionKind.CurrencyExchange, (Czk, -20000), (Usd, 1000)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Usd, -1000), (Stock, 10)),
        ];

        var effect = Effect(transactions, Day("2026-01-06"), Day("2026-01-06"));
        var usd = Part(effect, "USD");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usd.Profit, Is.EqualTo(10 * ((110 * 22m) - (100 * 20m))));
            Assert.That(usd.Fx, Is.EqualTo(10 * 110 * (22m - 20m)), "the rate moves at the price of the day");
            Assert.That(usd.Price, Is.EqualTo(10 * (110m - 100m) * 20), "the price moves at the rate of the day before");
            Assert.That(usd.RateFrom, Is.EqualTo(20m));
            Assert.That(usd.RateTo, Is.EqualTo(22m));
        }
    }

    [Test]
    public void CashInAForeignCurrencyEarnsOnlyByTheRate()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Usd, 100)),
        ];

        var usd = Part(Effect(transactions, from: null, Day("2026-01-08")), "USD");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usd.Profit, Is.EqualTo(100m));
            Assert.That(usd.Fx, Is.EqualTo(100m));
            Assert.That(usd.Price, Is.Zero);
            Assert.That(usd.Cash, Is.EqualTo(2100m));
            Assert.That(usd.FxDays, Is.EqualTo([0m, 200m, 200m, 100m]), "the rate effect sums up day by day");
        }
    }

    [Test]
    public void CryptoQuotedInDollarsAndTheKorunaHaveNoRateEffect()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 30000)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Czk, -20000), (Coin, 1)),
        ];

        var effect = Effect(transactions, from: null, Day("2026-01-06"));
        var crypto = Part(effect, AssetCurrency.Crypto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(crypto.Profit, Is.EqualTo((1100 * 22m) - 20000));
            Assert.That(crypto.Fx, Is.Null);
            Assert.That(crypto.Price, Is.EqualTo(crypto.Profit));
            Assert.That(Part(effect, "CZK").Fx, Is.Null);
            Assert.That(effect.Fx, Is.Zero);
        }
    }

    [Test]
    public void TheDayOfABuyHasNoRateEffectOnWhatWasBought()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 10000)),
            Transaction(Main, "2026-01-06", TransactionKind.Buy, (Czk, -2420), (Stock, 1)),
        ];

        var effect = Effect(transactions, from: null, Day("2026-01-06"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Part(effect, "USD").Fx, Is.Zero);
            Assert.That(Part(effect, "USD").Profit, Is.Zero, "a buy at the close of the day earns nothing");
            Assert.That(Part(effect, "CZK").Profit, Is.Zero, "the koruna that paid keeps nothing");
        }
    }

    [Test]
    public void PayoutsFeesAndExchangesAreIncomeOfTheirPart()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 21000)),
            Transaction(Main, "2026-01-05", TransactionKind.CurrencyExchange, (Czk, -21000), (Usd, 1000)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Usd, -501), (Stock, 5)) with { Fee = 1 },
            Transaction(Main, "2026-01-05", TransactionKind.Dividend, (Usd, 10)) with { SubjectAssetId = Stock },
            Transaction(Main, "2026-01-05", TransactionKind.Interest, (Usd, 2)),
            Transaction(Main, "2026-01-05", TransactionKind.Fee, (Usd, -3)),
        ];

        var usd = Part(Effect(transactions, from: null, Day("2026-01-05")), "USD");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usd.Income, Is.EqualTo(-1000m + ((10 + 2 - 3 - 1) * 20)), "the exchange lost a koruna per dollar against ČNB, the trade paid its fee");
            Assert.That(usd.Price, Is.Zero, "the buy at the close moved nothing but its fee");
            Assert.That(usd.Fx, Is.Zero);
        }
    }

    [Test]
    public void ThePartsSumToTheProfitOfTheSelection()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 100000)),
            Transaction(Main, "2026-01-05", TransactionKind.CurrencyExchange, (Czk, -41000), (Usd, 2000)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Usd, -1002), (Stock, 10)) with { Fee = 2 },
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Czk, -2500), (Fund, 10)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Czk, -5000), (LocalFund, 100)),
            Transaction(Main, "2026-01-06", TransactionKind.Buy, (Czk, -22000), (Coin, 1)),
            Transaction(Main, "2026-01-06", TransactionKind.Dividend, (Usd, 7)) with { SubjectAssetId = Stock },
            Transaction(Main, "2026-01-07", TransactionKind.StockSplit, (Stock, 10)),
            Transaction(Main, "2026-01-07", TransactionKind.Reward, (Coin, 0.01m)),
            Transaction(Main, "2026-01-07", TransactionKind.Interest, (Czk, 15)),
            Transaction(Main, "2026-01-07", TransactionKind.Sell, (Stock, -5), (Usd, 290)),
            Transaction(Main, "2026-01-08", TransactionKind.Fee, (Czk, -40)),
            Transaction(Main, "2026-01-08", TransactionKind.Withdrawal, (Usd, -100)),
            Transaction(Second, "2026-01-05", TransactionKind.Deposit, (Czk, 5000)),
            Transaction(Second, "2026-01-05", TransactionKind.Buy, (Czk, -5000), (LocalFund, 100)),
            .. Transfer(Second, Main, "2026-01-08", LocalFund, 50),
        ];

        HashSet<Guid> selected = [Main];

        foreach (var from in new DateOnly?[] { null, Day("2026-01-07") })
        {
            var effect = Allocation.ByCurrencies(Assets, Prices, transactions, selected, from, Day("2026-01-08")).Effect;
            var history = InvestmentHistory.Calculate(Assets, Prices, transactions, selected, [], from, Day("2026-01-08"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(effect.Profit, Is.EqualTo(history.Selected.Period.Profit), "the parts sum to Zisk za období");
                Assert.That(effect.Parts.Sum(static part => part.Profit), Is.EqualTo(effect.Profit));

                foreach (var part in effect.Parts)
                    Assert.That(part.Price + part.Income + (part.Fx ?? 0), Is.EqualTo(part.Profit), $"price, income and rate make the profit of {part.Key}");

                Assert.That(effect.FxDays[^1], Is.EqualTo(effect.Fx), "the rate effect sums up to the one of the range");
            }
        }
    }

    [Test]
    public void ATransferOutOfTheSelectionTakesEachAssetsGainFromItsOwnPart()
    {
        var transferOut = Transaction(Main, "2026-01-07", TransactionKind.TransferOut, (Stock, -10), (Fund, -1));
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 20250)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Czk, -20000), (Stock, 10)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Czk, -250), (Fund, 1)),
            transferOut,
            Transaction(Second, "2026-01-07", TransactionKind.TransferIn, (Stock, 10), (Fund, 1)) with { TransferOutTransactionId = transferOut.Id },
        ];

        var effect = Effect(transactions, from: null, Day("2026-01-08"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Part(effect, "USD").Profit, Is.Zero, "the stock's loss leaves with it");
            Assert.That(Part(effect, "EUR").Profit, Is.Zero, "the fund's gain leaves with it");
        }
    }

    [Test]
    public void APeriodsPartsSumToItsProfitWithATransferInWithoutAPrice()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 100)),
            Transaction(Second, "2026-01-05", TransactionKind.Deposit, (Czk, 20500)),
            Transaction(Second, "2026-01-05", TransactionKind.Buy, (Czk, -20000), (Stock, 10)),
            Transaction(Second, "2026-01-05", TransactionKind.Buy, (Czk, -500), (Unpriced, 10)),
            .. Transfer(Second, Main, "2026-01-07", Stock, 10),
            .. Transfer(Second, Main, "2026-01-07", Unpriced, 10),
        ];

        var effect = Effect(transactions, Day("2026-01-06"), Day("2026-01-08"));
        var history = InvestmentHistory.Calculate(Assets, Prices, transactions, new HashSet<Guid> { Main }, [], Day("2026-01-06"), Day("2026-01-08"));

        Assert.That(effect.Profit, Is.EqualTo(history.Selected.Period.Profit), "the parts sum to Zisk za období");
    }

    [Test]
    public void ThePartsGoByTheCurrencyOfTheirQuoteAndCryptoIsOne()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 10000), (Usd, 10), (Eur, 10)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Czk, -2000), (Stock, 1)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Czk, -250), (Fund, 1)),
            Transaction(Main, "2026-01-05", TransactionKind.Buy, (Czk, -1000), (Coin, 0.05m)),
        ];

        var set = Allocation.ByCurrencies(Assets, Prices, transactions, new HashSet<Guid> { Main }, from: null, Day("2026-01-05")).Allocation;

        Assert.That(
            set.Parts.Select(static part => (part.Key, part.Value)),
            Is.EquivalentTo([("CZK", 6750m), ("USD", 200m + 2000), ("EUR", 250m + 250), (AssetCurrency.Crypto, 1000m)]));
    }

    private static CurrencyEffect Effect(HistoryTransaction[] transactions, DateOnly? from, DateOnly to)
    {
        return Allocation.ByCurrencies(Assets, Prices, transactions, new HashSet<Guid> { Main }, from, to).Effect;
    }

    private static CurrencyEffectPart Part(CurrencyEffect effect, string key)
    {
        return effect.Parts.Single(part => string.Equals(part.Key, key, StringComparison.Ordinal));
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }

    private static HistoryPrice Price(Guid assetId, string day, decimal close)
    {
        return new HistoryPrice(assetId, Day(day), close);
    }

    private static HistoryTransaction Transaction(Guid portfolioId, string day, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new HistoryTransaction(
            Guid.CreateVersion7(),
            portfolioId,
            Day(day),
            kind,
            TransferOutTransactionId: null,
            Confirmed: false,
            entries.Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity)).ToArray());
    }

    private static List<HistoryTransaction> Transfer(Guid fromPortfolioId, Guid toPortfolioId, string day, Guid assetId, decimal quantity)
    {
        var transferOut = Transaction(fromPortfolioId, day, TransactionKind.TransferOut, (assetId, -quantity));

        var transferIn = Transaction(toPortfolioId, day, TransactionKind.TransferIn, (assetId, quantity)) with { TransferOutTransactionId = transferOut.Id };

        return [transferOut, transferIn];
    }
}
