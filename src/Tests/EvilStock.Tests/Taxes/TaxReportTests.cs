using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Tests.Taxes;

public class TaxReportTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Usd = Guid.CreateVersion7();

    private static readonly Guid Stock = Guid.CreateVersion7();

    private static readonly Guid CzechStock = Guid.CreateVersion7();

    private static readonly Guid Bond = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid Usdc = Guid.CreateVersion7();

    private static readonly Guid LookAlike = Guid.CreateVersion7();

    private static readonly Guid Account = Guid.CreateVersion7();

    private static readonly Guid Portfolio = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Usd, AssetKind.Currency, Czk, "USD"),
        new(Stock, AssetKind.Stock, Usd, "ACME", "US0000000001"),
        new(CzechStock, AssetKind.Stock, Czk, "CZCO", "CZ0000000001"),
        new(Bond, AssetKind.Fund, Usd, "BOND", "XS0000000001"),
        new(Coin, AssetKind.Crypto, Usd, "COIN"),
        new(Usdc, AssetKind.Crypto, Usd, "USDC"),
        new(LookAlike, AssetKind.Crypto, Usd, "USDX"),
    ];

    // One dollar is 20 korunas every day of 2023 to 2026.
    private static readonly HistoryPrice[] FlatRates = [new(Usd, new DateOnly(2023, 1, 1), 20)];

    [Test]
    public void SalesWithinTheLimitAreExempt()
    {
        var report = Calculate([Sale(Stock, "2026-05-01", 2000, Lot("2026-01-05", 10, 1000))]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Securities.WithinLimit, Is.True);
            Assert.That(report.Securities.Sales.Single().Status, Is.EqualTo(TaxSaleStatus.ExemptLimit));
            Assert.That(report.Securities.Base, Is.Zero);
            Assert.That(report.Filing, Is.Empty);
        }
    }

    [Test]
    public void AboveTheLimitLotsHeldOverThreeYearsAreExemptAndTheRestIsTaxed()
    {
        var report = Calculate(
        [
            Sale(Stock, "2026-05-01", 6000, Lot("2022-01-05", 10, 1000), Lot("2025-01-05", 10, 2000)),
            Sale(Stock, "2026-06-01", 2000, Lot("2025-02-05", 5, 1200)),
        ]);
        var sales = report.Securities.Sales;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Securities.LimitIncome, Is.EqualTo(160_000m), "every sale counts towards the limit");
            Assert.That(sales.Select(static sale => sale.Status), Is.EqualTo([TaxSaleStatus.PartlyExempt, TaxSaleStatus.Taxable]));
            Assert.That(sales[0].ExemptIncome, Is.EqualTo(60_000m));
            Assert.That(report.Securities.TaxableIncome, Is.EqualTo(100_000m));
            Assert.That(report.Securities.Expenses, Is.EqualTo(64_000m));
            Assert.That(report.Securities.Tax, Is.EqualTo(36_000m * 0.23m));
            Assert.That(
                report.Filing.Select(static row => (row.Row, row.Line, row.Value)),
                Is.EqualTo([
                    ("D", TaxFilingLine.SecuritiesIncome, 100_000m),
                    ("D", TaxFilingLine.SecuritiesExpenses, 64_000m),
                    ("D", TaxFilingLine.SecuritiesDifference, 36_000m),
                    ("207", TaxFilingLine.OtherIncome, 100_000m),
                    ("208", TaxFilingLine.OtherExpenses, 64_000m),
                    ("209", TaxFilingLine.OtherBase, 36_000m),
                ]));
        }
    }

    [Test]
    public void TheHoldingTestPassesTheDayAfterThreeYears()
    {
        var report = Calculate(
        [
            Sale(Stock, "2026-03-10", 6000, Lot("2023-03-10", 1, 100)),
            Sale(Stock, "2026-03-11", 6000, Lot("2023-03-10", 1, 100)),
        ]);

        Assert.That(report.Securities.Sales.Select(static sale => sale.Status), Is.EqualTo([TaxSaleStatus.Taxable, TaxSaleStatus.ExemptTest]));
    }

    [Test]
    public void ALossIsOffsetAgainstTheGainsOfTheYear()
    {
        var report = Calculate(
        [
            Sale(Stock, "2026-05-01", 6000, Lot("2025-01-05", 10, 4000)),
            Sale(Stock, "2026-06-01", 1000, Lot("2025-02-05", 10, 3000)),
        ]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Securities.Sales.Select(static sale => sale.Status), Is.EqualTo([TaxSaleStatus.Taxable, TaxSaleStatus.LossOffset]));
            Assert.That(report.Securities.Base, Is.Zero, "the loss of 40 000 Kč offsets the gain of 40 000 Kč");
        }
    }

    [Test]
    public void ASaleFeeIsAnExpenseOfTheTaxablePart()
    {
        var report = Calculate([Sale(Stock, "2026-05-01", 6000, Lot("2025-01-05", 10, 4000)) with { Fee = new TaxAmount(Usd, 50) }]);

        Assert.That(report.Securities.Expenses, Is.EqualTo(81_000m));
    }

    [Test]
    public void AnEmoneyTokenIsOutsideTheLimitButPassesTheHoldingTest()
    {
        var report = Calculate(
        [
            Sale(Coin, "2026-05-01", 1000, Lot("2025-01-05", 1, 500)),
            Sale(Usdc, "2026-05-01", 1000, Lot("2025-01-05", 1000, 1000)),
            Sale(Usdc, "2026-05-02", 1000, Lot("2022-01-05", 1000, 1100)),
        ]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Crypto.LimitIncome, Is.EqualTo(20_000m), "a token does not count towards the limit");
            Assert.That(report.Crypto.Sales.Select(static sale => sale.Status), Is.EqualTo([TaxSaleStatus.ExemptLimit, TaxSaleStatus.Taxable, TaxSaleStatus.ExemptTest]));
            Assert.That(report.Crypto.Base, Is.Zero, "the loss of an exempt sale offsets nothing");
            Assert.That(report.Crypto.Expenses, Is.EqualTo(20_000m));
            Assert.That(report.Warnings.Single(static warning => warning.Kind == TaxReportWarningKind.ExemptStablecoin).Day, Is.EqualTo(Day("2026-05-02")));
        }
    }

    [Test]
    public void TheCryptoHoldingTestAppliesToSalesFrom15February2025()
    {
        TaxDisposal[] sales =
        [
            Sale(Coin, "2025-02-14", 5000, Lot("2020-01-05", 1, 100)),
            Sale(Coin, "2025-02-15", 6000, Lot("2020-01-05", 1, 100)),
        ];

        var report = Calculate(sales, year: 2025);

        Assert.That(report.Crypto.Sales.Select(static sale => sale.Status), Is.EqualTo([TaxSaleStatus.Taxable, TaxSaleStatus.ExemptTest]));
    }

    [Test]
    public void In2025OnlyCryptoSalesFrom15FebruaryCountTowardsTheLimit()
    {
        TaxDisposal[] sales =
        [
            Sale(Coin, "2025-01-10", 2500, Lot("2024-01-05", 1, 100)),
            Sale(Coin, "2025-04-10", 4000, Lot("2024-01-05", 1, 100)),
        ];

        var report = Calculate(sales, year: 2025);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Crypto.LimitIncome, Is.EqualTo(80_000m));
            Assert.That(report.Crypto.Sales.Select(static sale => sale.Status), Is.EqualTo([TaxSaleStatus.Taxable, TaxSaleStatus.ExemptLimit]));
            Assert.That(report.Crypto.TaxableIncome, Is.EqualTo(50_000m));
        }
    }

    [Test]
    public void CryptoHasNoLimitBefore2025()
    {
        var report = Calculate([Sale(Coin, "2024-05-01", 100, Lot("2024-01-05", 1, 50))], year: 2024);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((report.Crypto.Limit, report.Crypto.WithinLimit), Is.EqualTo(((decimal?)null, false)));
            Assert.That(report.Securities.Limit, Is.EqualTo(100_000m));
        }
    }

    [Test]
    public void CryptoIncomeExemptByTheTestAbove40MillionIsTaxedInProportion()
    {
        var report = Calculate([Sale(Coin, "2026-05-01", 2_500_000, Lot("2020-01-05", 10, 0))]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Crypto.Exempt, Is.EqualTo(40_000_000m));
            Assert.That(report.Crypto.TaxableIncome, Is.EqualTo(10_000_000m));
            Assert.That(report.Warnings.Select(static warning => warning.Kind), Does.Contain(TaxReportWarningKind.ExemptNotice));
        }
    }

    [Test]
    public void SecuritiesExemptByTheTestAreCappedOnlyIn2025()
    {
        TaxDisposal[] sales = [Sale(Stock, "2025-05-01", 2_500_000, Lot("2020-01-05", 10, 0))];

        var capped = Calculate(sales, year: 2025);
        var before = Calculate(sales.Select(static sale => sale with { Day = new DateOnly(2024, 5, 1) }).ToArray(), year: 2024);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(capped.Securities.TaxableIncome, Is.EqualTo(10_000_000m));
            Assert.That(before.Securities.TaxableIncome, Is.Zero, "no cap before 2025");
        }
    }

    [Test]
    public void TheUniformRateConvertsTheIncomeByTheYearOfTheSaleAndTheCostByTheYearOfPurchase()
    {
        HistoryPrice[] prices =
        [
            .. Enumerable.Range(1, 12).Select(static month => new HistoryPrice(Usd, new DateOnly(2025, month, 28), 22)),
            .. Enumerable.Range(1, 12).Select(static month => new HistoryPrice(Usd, new DateOnly(2026, month, 28), 24)),
            new(Usd, new DateOnly(2026, 5, 1), 25),
        ];
        TaxDisposal[] sales = [Sale(Stock, "2026-05-01", 6000, Lot("2025-03-05", 10, 4000))];

        var daily = Calculate(sales, prices: prices);
        var uniform = Calculate(sales, prices: prices, rate: TaxRateKind.Uniform);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((daily.Securities.TaxableIncome, daily.Securities.Expenses), Is.EqualTo((150_000m, 88_000m)), "the daily rates of the sale and of the purchase");
            Assert.That((uniform.Securities.TaxableIncome, uniform.Securities.Expenses), Is.EqualTo((144_000m, 88_000m)), "the uniform rates of 2026 and 2025");
        }
    }

    [Test]
    public void OnlyTheReportYearWithoutAUniformRateFallsBackToTheDailyOne()
    {
        HistoryPrice[] prices =
        [
            new(Usd, new DateOnly(2024, 12, 31), 21),
            .. Enumerable.Range(1, 12).Select(static month => new HistoryPrice(Usd, new DateOnly(2026, month, 28), 24)),
        ];
        TaxDisposal[] sales = [Sale(Stock, "2026-05-01", 6000, Lot("2024-12-31", 10, 4000))];
        var partial = prices.Where(static price => price.Day.Month > 1).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Calculate(sales, prices: prices, rate: TaxRateKind.Uniform).Fallback, Is.False, "a cost of a year without a uniform rate");
            Assert.That(Calculate(sales, prices: partial, rate: TaxRateKind.Uniform).Fallback, Is.True, "a report year without January");
        }
    }

    // A sale the limit exempts takes nothing from the cost, so its rate is of no interest.
    [TestCase(2000, false)]
    [TestCase(6000, true)]
    public void OnlyATaxableSaleAsksForTheRateOfTheAllocationYear(int incomeDollars, bool asks)
    {
        TaxDisposal[] sales = [Sale(Stock, "2026-05-01", incomeDollars, Lot("2025-03-05", 10, 4000) with { Granted = true })];
        var lots = new TaxLotSet([.. sales], [], [], [], [], []);
        var grantRates = new Dictionary<int, TaxGrantRate> { [2025] = new(TaxRateKind.Daily, Chosen: false) };
        var rates = new TaxRates(Assets, FlatRates, Day("2026-12-31"));
        var portfolios = new[] { new TaxPortfolio(Portfolio, Account, Platform.EmployeeShares) };
        var input = new TaxReportInput(2026, lots, rates, Assets, [], portfolios, new Dictionary<Guid, decimal>()) { GrantRates = grantRates };

        var report = TaxReport.Calculate(input, TaxRateKind.Daily, 0.23m);

        Assert.That(report.Warnings.Exists(static warning => warning.Kind == TaxReportWarningKind.UnchosenGrantRate), Is.EqualTo(asks));
    }

    [Test]
    public void ForeignDividendsCreditTheTaxWithheldUpToFifteenPercentPerCountry()
    {
        HistoryTransaction[] transactions =
        [
            Dividend(Stock, "2026-03-01", net: 85, gross: 100),
            Dividend(Stock, "2026-06-01", net: 70, gross: 100),
            Dividend(CzechStock, "2026-06-01", net: 85, gross: null),
        ];

        var report = Calculate([], transactions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Foreign.Gross, Is.EqualTo(4000m), "the Czech dividend is outside the return");
            Assert.That(report.Foreign.Withheld, Is.EqualTo(900m));
            Assert.That(report.Foreign.Credit, Is.EqualTo(600m), "fifteen percent of the gross");
            Assert.That(report.Foreign.ToPay, Is.Zero);
            Assert.That(report.Filing.Single(static row => row.Line == TaxFilingLine.TaxAfterCredit).Value, Is.Zero);
        }
    }

    [Test]
    public void AttachmentFourRoundsTheBaseDownAndCreditsOnlyCountriesThatWithheld()
    {
        HistoryTransaction[] transactions =
        [
            Dividend(Stock, "2026-03-01", net: 425, gross: 500),
            Interest("2026-06-30", net: 117.25m),
        ];

        FilingValue[] expected =
            [new("401a", 12_345), new("406", 12_345), new("409", 12_300), new("410", 1_845), new("411", 10_000), new("412", 1_500), new("413", 1_500), new("414", 345)];

        var report = Calculate([], transactions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Rows(report), Is.EqualTo(expected));
            Assert.That((report.Foreign.Tax, report.Foreign.Credit, report.Foreign.ToPay), Is.EqualTo((1_845m, 1_500m, 345m)), "the tile takes the rows");
        }
    }

    // Uniform rate 22, daily 24 in March and 20 in September; paid in korunas.
    [TestCase("2026-09-01", 2000, 0)]
    [TestCase("2026-03-02", 2040, 330)]
    public void TheShareWithheldFromAPayoutInAnotherCurrencyIsTakenAtTheDailyRate(string day, int netKorunas, int withheld)
    {
        HistoryPrice[] prices =
        [
            .. Enumerable.Range(1, 12).Select(static month => new HistoryPrice(Usd, new DateOnly(2026, month, 28), 22)),
            new(Usd, new DateOnly(2026, 3, 2), 24),
            new(Usd, new DateOnly(2026, 9, 1), 20),
        ];
        var dividend = Dividend(Stock, day, net: netKorunas, gross: 100) with { Entries = [new HistoryEntry(Czk, netKorunas)] };

        var daily = Calculate([], [dividend], prices: prices);
        var uniform = Calculate([], [dividend], prices: prices, rate: TaxRateKind.Uniform);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(uniform.Foreign.Withheld, Is.EqualTo((decimal)withheld), "the share of the daily rate, not the gap between the rates");
            Assert.That(daily.Foreign.Withheld, Is.EqualTo(withheld == 0 ? 0m : 360m));
        }
    }

    [Test]
    public void TaxWithheldAboveTheTreatyRateGoesIntoTheReturnAtFifteenPercentAndWarns()
    {
        FilingValue[] expected = [new("412", 1_500), new("413", 1_500)];

        var report = Calculate([], [Dividend(Stock, "2026-03-01", net: 350, gross: 500)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Rows(report).Where(static row => row.Row is "412" or "413"), Is.EqualTo(expected));
            Assert.That(report.Foreign.Withheld, Is.EqualTo(3_000m), "all the tax withheld abroad");
            Assert.That(report.Warnings.Single().Kind, Is.EqualTo(TaxReportWarningKind.ExcessWithholding));
        }
    }

    // 500 dollars at 20, 15 % withheld: the credit stops at the treaty rate of the country.
    [TestCase("US0000000001", 1_500, false, false)]
    [TestCase("NL0000000001", 1_000, true, false)]
    [TestCase("KY0000000001", 1_500, false, true)]
    public void TheCreditStopsAtTheTreatyRateOfTheCountry(string isin, int credit, bool excess, bool unverified)
    {
        var dividend = Dividend(Stock, "2026-03-01", net: 425, gross: 500);
        var assets = Assets.Select(asset => asset.Id == Stock ? asset with { Isin = isin } : asset).ToArray();
        var lots = new TaxLotSet([], [], [], [], [], []);
        var rates = new TaxRates(assets, FlatRates, Day("2026-12-31"));
        var portfolios = new[] { new TaxPortfolio(Portfolio, Account, Platform.Trading212) };
        var input = new TaxReportInput(2026, lots, rates, assets, [dividend], portfolios, new Dictionary<Guid, decimal>());

        var report = TaxReport.Calculate(input, TaxRateKind.Daily, 0.23m);
        var kinds = report.Warnings.ConvertAll(static warning => warning.Kind);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Foreign.PaidAbroad, Is.EqualTo((decimal)credit));
            Assert.That(kinds.Contains(TaxReportWarningKind.ExcessWithholding), Is.EqualTo(excess));
            Assert.That(kinds.Contains(TaxReportWarningKind.UnverifiedTreatyRate), Is.EqualTo(unverified), "a rate nobody read in the treaty is said");
        }
    }

    [Test]
    public void TheCreditNeverExceedsTheTaxOfTheBaseRoundedDown()
    {
        var report = Calculate([], [Dividend(Stock, "2026-03-01", net: 427.125m, gross: 502.5m)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Foreign.Tax, Is.EqualTo(1_500m), "15 % of 10 000");
            Assert.That(report.Foreign.Credit, Is.EqualTo(1_500m), "the credit stops at the tax");
            Assert.That(report.Foreign.ToPay, Is.Zero);
        }
    }

    [Test]
    public void ExpensesAboveTheTaxableIncomeAreClaimedUpToItAndTheLossIsLeft()
    {
        var report = Calculate([Sale(Stock, "2026-05-01", 6000, Lot("2025-01-10", 10, 7000))]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((report.Securities.ClaimableExpenses, report.Securities.UnclaimedLoss), Is.EqualTo((120_000m, 20_000m)));
            Assert.That(report.Securities.Base, Is.Zero);
        }
    }

    [Test]
    public void OnlyAnExemptSaleAboveFiveMillionIsNotified()
    {
        var twoSales = Calculate(
        [
            Sale(Stock, "2026-05-01", 150_000, Lot("2023-01-05", 10, 0)),
            Sale(Stock, "2026-06-01", 150_000, Lot("2023-01-05", 10, 0)),
        ]);
        var oneSale = Calculate([Sale(Stock, "2026-05-01", 300_000, Lot("2023-01-05", 10, 0))]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(twoSales.Warnings, Is.Empty, "two exempt sales of 3 million each");
            Assert.That(oneSale.Warnings.Single().Kind, Is.EqualTo(TaxReportWarningKind.ExemptNotice), "one exempt sale of 6 million");
        }
    }

    [Test]
    public void TheKindsOfSalesOnAPlatformAbroadCarryTheCodeZ()
    {
        var report = Calculate([Sale(Stock, "2026-05-01", 6000, Lot("2025-01-10", 10, 4000))]);

        Assert.That(report.Filing.Where(static row => string.Equals(row.Row, "D", StringComparison.Ordinal)).Select(static row => row.Code), Is.All.EqualTo("z"));
    }

    [Test]
    public void AnEmployeeShareSaleIsAbroadByTheIsinOfItsAsset()
    {
        var foreign = Calculate([Sale(Stock, "2026-05-01", 6000, Lot("2025-01-10", 10, 4000))], platform: Platform.EmployeeShares);
        var czech = Calculate([Sale(CzechStock, "2026-05-01", 6000, Lot("2025-01-10", 10, 4000))], platform: Platform.EmployeeShares);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(foreign.Filing.Where(static row => string.Equals(row.Row, "D", StringComparison.Ordinal)).Select(static row => row.Code), Is.All.EqualTo("z"));
            Assert.That(czech.Filing.Where(static row => string.Equals(row.Row, "D", StringComparison.Ordinal)).Select(static row => row.Code), Is.All.Null);
        }
    }

    [Test]
    public void ADividendOfAnInternationalIsinHasAnUnknownCountry()
    {
        var report = Calculate([], [Dividend(Bond, "2026-03-01", net: 100, gross: 100)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Foreign.Countries.Single().Country, Is.Empty);
            Assert.That(report.Warnings.Single().Kind, Is.EqualTo(TaxReportWarningKind.UnknownCountry));
        }
    }

    [Test]
    public void TheCreditWithoutAKnownCountryIsCappedForEachAsset()
    {
        var report = Calculate([], [Dividend(Bond, "2026-03-01", net: 70, gross: 100), Dividend(Coin, "2026-03-01", net: 100, gross: 100)]);

        Assert.That(report.Foreign.Countries.Single().Credit, Is.EqualTo(300m), "withholding of one asset must not use the cap of another");
    }

    [Test]
    public void ADividendWithoutItsGrossAmountWarns()
    {
        var report = Calculate([], [Dividend(Stock, "2026-03-01", net: 85, gross: null)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Foreign.Gross, Is.EqualTo(1700m));
            Assert.That(report.Warnings.Single().Kind, Is.EqualTo(TaxReportWarningKind.MissingGross));
        }
    }

    [Test]
    public void AGrantIsIncomeTaxedAtTheRateOfItsAccountAndYear()
    {
        TaxGrant[] grants = [new(Guid.CreateVersion7(), Account, Stock, Day("2026-04-01"), 10, new TaxAmount(Usd, 1000))];

        var withRate = Calculate([], grants: grants, shareRate: 0.4581m);
        var without = Calculate([], grants: grants);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withRate.Shares.Tax, Is.EqualTo(20_000m * 0.4581m));
            Assert.That(withRate.Filing.Single().Line, Is.EqualTo(TaxFilingLine.SharesIncome));
            Assert.That(without.Shares.Tax, Is.Zero);
            Assert.That(without.Warnings.Single().Kind, Is.EqualTo(TaxReportWarningKind.MissingShareRate));
        }
    }

    [Test]
    public void EachKindOfRewardOfTheYearIsExemptUpToItsOwnLimit()
    {
        TaxReward[] rewards =
        [
            Reward(TaxRewardKind.Staking, "2026-03-01", 1200),
            Reward(TaxRewardKind.Staking, "2026-09-01", 1300),
            Reward(TaxRewardKind.Staking, "2025-12-31", 1000),
            Reward(TaxRewardKind.Gift, "2026-05-01", 100),
        ];

        (TaxRewardKind, int, decimal, bool)[] expected = [(TaxRewardKind.Staking, 2, 50_000m, true), (TaxRewardKind.Gift, 1, 2_000m, true)];

        var report = Calculate([], rewards: rewards);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(report.Rewards.Rows.Select(static row => (row.Kind, row.Count, row.Income, row.Exempt)), Is.EqualTo(expected));
            Assert.That(report.Filing, Is.Empty);
            Assert.That(report.Estimate, Is.Zero);
        }
    }

    [Test]
    public void ARewardKindAboveItsLimitIsTaxedInFullInItsOwnRowOfTheReturn()
    {
        TaxReward[] rewards =
        [
            Reward(TaxRewardKind.Staking, "2026-03-01", 1500),
            Reward(TaxRewardKind.Staking, "2026-09-01", 1100),
            Reward(TaxRewardKind.Gift, "2026-05-01", 100),
        ];

        (string, decimal, string?)[] filing = [("F", 52_000m, "z"), ("F", 0m, "z"), ("F", 52_000m, "z"), ("207", 52_000m, null), ("208", 0m, null), ("209", 52_000m, null)];

        var report = Calculate([], rewards: rewards);
        var staking = report.Rewards.Rows[0];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((staking.Exempt, staking.TaxableIncome, staking.Tax), Is.EqualTo((false, 52_000m, 52_000m * 0.23m)));
            Assert.That(report.Rewards.Rows[1].TaxableIncome, Is.Zero);
            Assert.That(report.Filing.Select(static row => (row.Row, row.Value, row.Code)), Is.EqualTo(filing));
            Assert.That(report.Estimate, Is.EqualTo(52_000m * 0.23m));
        }
    }

    [Test]
    public void ACoinThatLooksLikeAStablecoinWarns()
    {
        var report = Calculate([Sale(LookAlike, "2026-05-01", 100, Lot("2026-01-05", 100, 100))]);

        Assert.That(report.Warnings.Single().Kind, Is.EqualTo(TaxReportWarningKind.UnknownStablecoin));
    }

    private static TaxReportSet Calculate(
        TaxDisposal[] disposals,
        HistoryTransaction[]? transactions = null,
        TaxGrant[]? grants = null,
        TaxReward[]? rewards = null,
        decimal? shareRate = null,
        HistoryPrice[]? prices = null,
        TaxRateKind rate = TaxRateKind.Daily,
        int year = 2026,
        Platform platform = Platform.Trading212)
    {
        IReadOnlyList<HistoryTransaction> history = transactions ?? [];
        var lots = new TaxLotSet([.. disposals], [], grants is null ? [] : [.. grants], rewards is null ? [] : [.. rewards], [], []);
        var rates = new TaxRates(Assets, prices ?? FlatRates, Day("2026-12-31"));
        var shareRates = shareRate is { } known ? new Dictionary<Guid, decimal> { [Account] = known } : [];
        var input = new TaxReportInput(year, lots, rates, Assets, history, [new TaxPortfolio(Portfolio, Account, platform)], shareRates);

        return TaxReport.Calculate(input, rate, 0.23m);
    }

    private static TaxReward Reward(TaxRewardKind kind, string day, decimal dollars)
    {
        return new TaxReward(Guid.CreateVersion7(), Portfolio, Day(day), kind, new TaxAmount(Usd, dollars));
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }

    private static TaxLot Lot(string acquired, decimal quantity, decimal costUsd)
    {
        return new TaxLot(Account, Stock, Day(acquired), quantity, new TaxAmount(Usd, costUsd));
    }

    private static TaxDisposal Sale(Guid assetId, string day, decimal incomeUsd, params TaxLot[] lots)
    {
        return new TaxDisposal(
            Guid.CreateVersion7(),
            Portfolio,
            Account,
            Day(day),
            TaxDisposalKind.Sale,
            assetId,
            lots.Sum(static lot => lot.Quantity),
            new TaxAmount(Usd, incomeUsd),
            Fee: null,
            lots.Select(lot => lot with { AssetId = assetId }).ToArray());
    }

    private static FilingValue[] Rows(TaxReportSet report)
    {
        return report.Filing.Where(static row => row.Attachment == 4).Select(static row => new FilingValue(row.Row, row.Value)).ToArray();
    }

    private static HistoryTransaction Interest(string day, decimal net)
    {
        return new HistoryTransaction(
            Guid.CreateVersion7(),
            Portfolio,
            Day(day),
            TransactionKind.Interest,
            TransferOutTransactionId: null,
            Confirmed: false,
            [new HistoryEntry(Usd, net)],
            SubjectAssetId: null,
            GrossAmount: null,
            GrossAssetId: null);
    }

    private static HistoryTransaction Dividend(Guid assetId, string day, decimal net, decimal? gross)
    {
        return new HistoryTransaction(
            Guid.CreateVersion7(),
            Portfolio,
            Day(day),
            TransactionKind.Dividend,
            TransferOutTransactionId: null,
            Confirmed: false,
            [new HistoryEntry(Usd, net)],
            assetId,
            GrossAmount: gross,
            GrossAssetId: gross is null ? null : Usd);
    }

    private sealed record FilingValue(string Row, decimal Value);
}
