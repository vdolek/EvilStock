using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Tests.Taxes;

public class TaxLotsTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Usd = Guid.CreateVersion7();

    private static readonly Guid Stock = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid OtherCoin = Guid.CreateVersion7();

    private static readonly Guid Broker = Guid.CreateVersion7();

    private static readonly Guid Wallet = Guid.CreateVersion7();

    private static readonly Guid BrokerMain = Guid.CreateVersion7();

    private static readonly Guid BrokerPie = Guid.CreateVersion7();

    private static readonly Guid WalletCoin = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Usd, AssetKind.Currency, Czk, "USD"),
        new(Stock, AssetKind.Stock, Usd, "ACME"),
        new(Coin, AssetKind.Crypto, Usd, "COIN"),
        new(OtherCoin, AssetKind.Crypto, Usd, "OTHER"),
    ];

    private static readonly Dictionary<Guid, Guid> Accounts = new()
    {
        [BrokerMain] = Broker,
        [BrokerPie] = Broker,
        [WalletCoin] = Wallet,
    };

    [Test]
    public void ASaleTakesTheOldestLotsAndIncludesItsFeeInTheIncome()
    {
        var sale = Transaction(BrokerMain, "2026-01-07", TransactionKind.Sell, (Stock, -15), (Usd, 2990)) with { Fee = 10 };

        var set = Calculate(
            [Price(Usd, "2026-01-05", 20)],
            [Buy(BrokerMain, "2026-01-05", Stock, 10, 1000), Buy(BrokerMain, "2026-01-06", Stock, 10, 1500), sale]);
        var disposal = set.Disposals.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(disposal.Kind, Is.EqualTo(TaxDisposalKind.Sale));
            Assert.That(disposal.Income, Is.EqualTo(new TaxAmount(Usd, 3000)), "the cash received and the fee");
            Assert.That(disposal.Fee, Is.EqualTo(new TaxAmount(Usd, 10)));
            Assert.That(disposal.Lots.Select(static lot => (lot.Acquired, lot.Quantity, lot.Cost)), Is.EqualTo([(Day("2026-01-05"), 10m, new TaxAmount(Usd, 1000)), (Day("2026-01-06"), 5m, new TaxAmount(Usd, 750))]));
            Assert.That(set.Open.Select(static lot => (lot.Acquired, lot.Quantity, lot.Cost)), Is.EqualTo([(Day("2026-01-06"), 5m, new TaxAmount(Usd, 750))]));
        }
    }

    [Test]
    public void ATransferBetweenAccountsCarriesTheDayAndCostAndItsNetworkFeeLeavesWithoutIncome()
    {
        var transferOut = Transaction(BrokerMain, "2026-02-01", TransactionKind.TransferOut, (Coin, -1));
        var transferIn = Transaction(WalletCoin, "2026-02-01", TransactionKind.TransferIn, (Coin, 0.9m)) with { TransferOutTransactionId = transferOut.Id };

        var set = Calculate(
            [Price(Usd, "2026-01-05", 20), Price(Coin, "2026-01-05", 100)],
            [Buy(BrokerMain, "2026-01-05", Coin, 1, 100), transferOut, transferIn]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Open.Single(), Is.EqualTo(new TaxLot(Wallet, Coin, Day("2026-01-05"), 0.9m, new TaxAmount(Usd, 90))));
            Assert.That(set.Disposals.Single().Kind, Is.EqualTo(TaxDisposalKind.Outflow), "the network fee");
            Assert.That(set.Disposals.Single().Income, Is.Null);
            Assert.That((set.Disposals.Single().AccountId, set.Disposals.Single().PortfolioId), Is.EqualTo((Broker, BrokerMain)), "the fee leaves the sending account");
            Assert.That(set.Warnings, Is.Empty);
        }
    }

    [Test]
    public void ATransferWithinAnAccountKeepsTheLots()
    {
        var transferOut = Transaction(BrokerMain, "2026-02-01", TransactionKind.TransferOut, (Stock, -10));
        var transferIn = Transaction(BrokerPie, "2026-02-01", TransactionKind.TransferIn, (Stock, 10)) with { TransferOutTransactionId = transferOut.Id };

        var set = Calculate(
            [Price(Usd, "2026-01-05", 20), Price(Stock, "2026-01-05", 100)],
            [Buy(BrokerMain, "2026-01-05", Stock, 10, 1000), transferOut, transferIn, Sell(BrokerPie, "2026-03-01", Stock, 4, 600)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Disposals.Single().Lots.Single(), Is.EqualTo(new TaxLot(Broker, Stock, Day("2026-01-05"), 4, new TaxAmount(Usd, 400))));
            Assert.That(set.Open.Single(), Is.EqualTo(new TaxLot(Broker, Stock, Day("2026-01-05"), 6, new TaxAmount(Usd, 600))));
        }
    }

    [Test]
    public void AnExchangeDisposesForTheValueOfWhatItReceivedAndAcquiresAtThatValue()
    {
        var set = Calculate(
            [Price(Usd, "2026-01-05", 20), Price(Coin, "2026-01-05", 100), Price(OtherCoin, "2026-01-05", 5)],
            [Buy(WalletCoin, "2026-01-05", Coin, 1, 80), Transaction(WalletCoin, "2026-01-06", TransactionKind.Exchange, (Coin, -1), (OtherCoin, 30))]);
        var disposal = set.Disposals.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(disposal.Kind, Is.EqualTo(TaxDisposalKind.Exchange));
            Assert.That(disposal.Income, Is.EqualTo(new TaxAmount(Usd, 150)));
            Assert.That(disposal.Lots.Single().Cost, Is.EqualTo(new TaxAmount(Usd, 80)));
            Assert.That(set.Open.Single(), Is.EqualTo(new TaxLot(Wallet, OtherCoin, Day("2026-01-06"), 30, new TaxAmount(Usd, 150))));
        }
    }

    [Test]
    public void AnExchangeWithCashCountsTheCashInKorunas()
    {
        var set = Calculate(
            [Price(Usd, "2026-01-05", 20), Price(Coin, "2026-01-05", 100), Price(OtherCoin, "2026-01-05", 5)],
            [Buy(WalletCoin, "2026-01-05", Coin, 1, 80), Transaction(WalletCoin, "2026-01-06", TransactionKind.Exchange, (Coin, -1), (OtherCoin, 30), (Usd, 50))]);

        Assert.That(set.Disposals.Single().Income, Is.EqualTo(new TaxAmount(Czk, (150 + 50) * 20m)));
    }

    [Test]
    public void ARewardIsALotAndIncomeOfItsKindAtTheValueOfTheDay()
    {
        var staking = Transaction(WalletCoin, "2026-01-05", TransactionKind.StakingReward, (Coin, 2));
        var gift = Transaction(WalletCoin, "2026-01-05", TransactionKind.Reward, (Coin, 1));

        var set = Calculate([Price(Usd, "2026-01-05", 20), Price(Coin, "2026-01-05", 50)], [staking, gift]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Open[0], Is.EqualTo(new TaxLot(Wallet, Coin, Day("2026-01-05"), 2, new TaxAmount(Usd, 100))));
            Assert.That(
                set.Rewards,
                Is.EquivalentTo([
                    new TaxReward(staking.Id, WalletCoin, Day("2026-01-05"), TaxRewardKind.Staking, new TaxAmount(Usd, 100)),
                    new TaxReward(gift.Id, WalletCoin, Day("2026-01-05"), TaxRewardKind.Gift, new TaxAmount(Usd, 50)),
                ]));
        }
    }

    [Test]
    public void UnpairedUnconfirmedTransfersWarnAndAConfirmedOneIsAtTheValueOfTheDay()
    {
        var set = Calculate(
            [Price(Usd, "2026-01-05", 20), Price(Coin, "2026-01-05", 50)],
            [
                Transaction(WalletCoin, "2026-01-05", TransactionKind.TransferIn, (Coin, 3)),
                Transaction(WalletCoin, "2026-01-06", TransactionKind.TransferIn, (Coin, 2)) with { Confirmed = true },
                Transaction(WalletCoin, "2026-01-07", TransactionKind.TransferOut, (Coin, -1)),
            ]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Warnings.Select(static warning => warning.Kind), Is.EqualTo([TaxWarningKind.UnpairedInflow, TaxWarningKind.UnpairedOutflow]));
            Assert.That(set.Disposals.Single().Lots.Single(), Is.EqualTo(new TaxLot(Wallet, Coin, Day("2026-01-05"), 1, Cost: null)), "the oldest lot, of unknown cost");
            Assert.That(set.Open.Select(static lot => lot.Cost), Is.EqualTo([null, new TaxAmount(Usd, 100)]));
        }
    }

    [Test]
    public void ASplitMultipliesThePiecesAndKeepsTheCost()
    {
        var set = Calculate(
            [Price(Usd, "2026-01-05", 20)],
            [Buy(BrokerMain, "2026-01-05", Stock, 10, 1000), Transaction(BrokerMain, "2026-01-06", TransactionKind.StockSplit, (Stock, 30))]);

        Assert.That(set.Open.Single(), Is.EqualTo(new TaxLot(Broker, Stock, Day("2026-01-05"), 40, new TaxAmount(Usd, 1000))));
    }

    [Test]
    public void AReverseSplitKeepsTheLotsAddingUpToThePosition()
    {
        var set = Calculate(
            [Price(Usd, "2026-01-05", 20)],
            [
                Buy(BrokerMain, "2026-01-05", Stock, 1, 100),
                Buy(BrokerMain, "2026-01-06", Stock, 2, 200),
                Transaction(BrokerMain, "2026-01-07", TransactionKind.StockSplit, (Stock, -1)),
                Sell(BrokerMain, "2026-01-08", Stock, 2, 400),
            ]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Open, Is.Empty);
            Assert.That(set.Warnings, Is.Empty);
        }
    }

    [Test]
    public void PiecesBeyondTheLotsHaveAnUnknownCostAndWarn()
    {
        var set = Calculate(
            [Price(Usd, "2026-01-05", 20)],
            [Buy(BrokerMain, "2026-01-05", Stock, 2, 200), Sell(BrokerMain, "2026-01-06", Stock, 3, 330)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Disposals.Single().Lots.Select(static lot => lot.Cost), Is.EqualTo([new TaxAmount(Usd, 200), null]));
            Assert.That(set.Warnings.Single().Kind, Is.EqualTo(TaxWarningKind.MissingLots));
        }
    }

    private static TaxLotSet Calculate(HistoryPrice[] prices, HistoryTransaction[] transactions)
    {
        return TaxLots.Calculate(Assets, prices, transactions, Accounts, Day("2026-12-31"));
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

    private static HistoryTransaction Buy(Guid portfolioId, string day, Guid assetId, decimal quantity, decimal paid)
    {
        return Transaction(portfolioId, day, TransactionKind.Buy, (Usd, -paid), (assetId, quantity));
    }

    private static HistoryTransaction Sell(Guid portfolioId, string day, Guid assetId, decimal quantity, decimal received)
    {
        return Transaction(portfolioId, day, TransactionKind.Sell, (assetId, -quantity), (Usd, received));
    }
}
