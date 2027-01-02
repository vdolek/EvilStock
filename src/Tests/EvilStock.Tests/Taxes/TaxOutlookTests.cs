using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Tests.Taxes;

public class TaxOutlookTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Usd = Guid.CreateVersion7();

    private static readonly Guid Stock = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid Usdc = Guid.CreateVersion7();

    private static readonly Guid Gbp = Guid.CreateVersion7();

    private static readonly Guid Account = Guid.CreateVersion7();

    private static readonly Guid Portfolio = Guid.CreateVersion7();

    private static readonly DateOnly Today = new(2026, 12, 18);

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Usd, AssetKind.Currency, Czk, "USD"),
        new(Stock, AssetKind.Stock, Usd, "ACME", "US0000000001"),
        new(Coin, AssetKind.Crypto, Usd, "COIN"),
        new(Usdc, AssetKind.Crypto, Usd, "USDC"),
        new(Gbp, AssetKind.Currency, Czk, "GBP"),
    ];

    // One dollar is 20 korunas, one share is 600 korunas today.
    private static readonly HistoryPrice[] FlatRates = [new(Usd, new DateOnly(2023, 1, 1), 20)];

    private static readonly Dictionary<Guid, decimal> Prices = new() { [Stock] = 600 };

    [Test]
    public void OnlyLotsThatPassTheTestWithinThreeMonthsAreListedWithTheirGain()
    {
        var outlook = Calculate(
            [
                Lot("2023-12-01", 1, 10),
                Lot("2024-01-10", 10, 100),
                Lot("2024-04-01", 1, 10),
            ],
            Platform.Trading212);

        var lot = outlook.Lots.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lot.ExemptFrom, Is.EqualTo(new DateOnly(2027, 1, 11)), "a lot is exempt from the day after three years");
            Assert.That(lot.Value, Is.EqualTo(6000m));
            Assert.That(lot.Cost, Is.EqualTo(2000m));
            Assert.That(lot.Gain, Is.EqualTo(4000m));
        }
    }

    [Test]
    public void LotsOfOneAssetBoughtOnOneDayInOneAccountAreOneLot()
    {
        var outlook = Calculate(
            [
                Lot("2024-01-10", 10, 100),
                Lot("2024-01-10", 5, 50),
                Lot("2024-01-11", 1, 10),
            ],
            Platform.Trading212);

        var lot = outlook.Lots[0];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outlook.Lots, Has.Count.EqualTo(2), "lots of one day are merged, other days stay apart");
            Assert.That(lot.Quantity, Is.EqualTo(15m));
            Assert.That(lot.Cost, Is.EqualTo(3000m));
            Assert.That(lot.Gain, Is.EqualTo(6000m));
        }
    }

    [Test]
    public void TheLimitLeftIsTheLimitLessTheIncomeAndNeverBelowZero()
    {
        var outlook = Calculate([], Platform.Trading212, Sale(Stock, 2000), Sale(Coin, 6000));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outlook.SecuritiesLeft, Is.EqualTo(60_000m));
            Assert.That(outlook.CryptoLeft, Is.Zero);
        }
    }

    [Test]
    public void AnEMoneyTokenPassesTheTestAndALotWithoutARateHasNoGain()
    {
        var outlook = Calculate(
            [
                Lot("2024-01-10", 10, 100) with { AssetId = Usdc },
                Lot("2024-01-11", 1, 10) with { Cost = new TaxAmount(Gbp, 10) },
            ],
            Platform.Trading212);

        var lot = outlook.Lots[1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outlook.Lots[0].AssetId, Is.EqualTo(Usdc), "the holding test applies to an e-money token");
            Assert.That(lot.Acquired, Is.EqualTo(new DateOnly(2024, 1, 11)));
            Assert.That(lot.Cost, Is.Null, "a cost without a rate is unknown, not zero");
            Assert.That(lot.Gain, Is.Null);
        }
    }

    [Test]
    public void ASaleOfEmployeeSharesTodayWithinTheLimitIsNotTaxed()
    {
        var shares = Calculate([Lot("2026-03-01", 5, 125)], Platform.EmployeeShares).Shares.Single();

        Assert.That(shares.SaleTax, Is.Zero);
    }

    [Test]
    public void ASaleOfEmployeeSharesTodayAboveTheLimitTaxesOnlyTheGainOfLotsShortOfTheTest()
    {
        TaxGrant[] grants = [new(Guid.CreateVersion7(), Account, Stock, new DateOnly(2026, 3, 1), 5, new TaxAmount(Usd, 125))];

        var shares = Calculate([Lot("2023-01-01", 1, 10), Lot("2026-03-01", 5, 125)], Platform.EmployeeShares, grants, Sale(Stock, 6000)).Shares.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shares.Granted, Is.EqualTo(2500m));
            Assert.That(shares.GrantTax, Is.EqualTo(1000m));
            Assert.That(shares.Held, Is.EqualTo(6m));
            Assert.That(shares.Value, Is.EqualTo(3600m));
            Assert.That(shares.SaleTax, Is.EqualTo(500m * 0.23m), "only the young lot's gain is taxed");
            Assert.That(shares.Net, Is.EqualTo(3600m - (500m * 0.23m)));
            Assert.That(shares.Incomplete, Is.False);
        }
    }

    private static TaxOutlookSet Calculate(TaxLot[] open, Platform platform, params TaxDisposal[] disposals)
    {
        return Calculate(open, platform, grants: [], disposals);
    }

    private static TaxOutlookSet Calculate(TaxLot[] open, Platform platform, TaxGrant[] grants, params TaxDisposal[] disposals)
    {
        var lots = new TaxLotSet([.. disposals], [.. open], [.. grants], [], [], Prices);
        var rates = new TaxRates(Assets, FlatRates, Today);
        var input = new TaxReportInput(
            Today.Year,
            lots,
            rates,
            Assets,
            [],
            [new TaxPortfolio(Portfolio, Account, platform)],
            new Dictionary<Guid, decimal> { [Account] = 0.4m });

        return TaxOutlook.Calculate(input, TaxReport.Calculate(input, TaxRateKind.Daily, 0.23m), Today);
    }

    private static TaxLot Lot(string acquired, decimal quantity, decimal costUsd)
    {
        return new TaxLot(Account, Stock, DateOnly.Parse(acquired, CultureInfo.InvariantCulture), quantity, new TaxAmount(Usd, costUsd));
    }

    private static TaxDisposal Sale(Guid assetId, decimal incomeUsd)
    {
        return new TaxDisposal(
            Guid.CreateVersion7(),
            Portfolio,
            Account,
            new DateOnly(2026, 5, 1),
            TaxDisposalKind.Sale,
            assetId,
            1,
            new TaxAmount(Usd, incomeUsd),
            Fee: null,
            [new TaxLot(Account, assetId, new DateOnly(2026, 1, 5), 1, new TaxAmount(Usd, incomeUsd))]);
    }
}
