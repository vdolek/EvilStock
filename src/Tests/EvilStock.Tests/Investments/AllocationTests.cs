using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class AllocationTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly Guid SameFund = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid Unpriced = Guid.CreateVersion7();

    private static readonly Guid Main = Guid.CreateVersion7();

    private static readonly Guid Second = Guid.CreateVersion7();

    private static readonly Guid Outside = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Fund, AssetKind.Fund, Czk, "FUND GY", "IE0000000001"),
        new(SameFund, AssetKind.Fund, Czk, "FUND_EQ", "IE0000000001", "Example Fund"),
        new(Coin, AssetKind.Crypto, Czk, "COIN"),
        new(Unpriced, AssetKind.Stock, Czk, "NOPRICE"),
    ];

    private static readonly HistoryPrice[] Prices =
    [
        Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 120),
        Price(SameFund, "2026-01-05", 100), Price(SameFund, "2026-01-07", 120),
        Price(Coin, "2026-01-05", 50), Price(Coin, "2026-01-06", 80),
    ];

    private static readonly HistoryTransaction[] Transactions =
    [
        Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 1000)),
        Buy(Main, "2026-01-05", Fund, 5, 500),
        Buy(Main, "2026-01-06", Coin, 2, 100),
        Transaction(Second, "2026-01-05", TransactionKind.Deposit, (Czk, 300)),
        Buy(Second, "2026-01-05", SameFund, 2, 200),
        Transaction(Outside, "2026-01-05", TransactionKind.Deposit, (Czk, 999)),
    ];

    [Test]
    public void ThePartsOfEveryDaySumToTheValueOfTheSelectionAndTheTotalsMatchTheHistory()
    {
        var selected = new HashSet<Guid> { Main, Second };
        var set = Allocation.ByAssets(Assets, Prices, Transactions, selected, static asset => asset.Kind.ToString(), from: null, Day("2026-01-07"));
        var history = InvestmentHistory.Calculate(Assets, Prices, Transactions, selected, [], from: null, Day("2026-01-07"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Totals, Is.EqualTo(history.Selected.Days.Select(static day => day.Value)), "the value of the selection is the one of Přehled");
            Assert.That(set.Parts.Select(static part => part.Key), Is.EqualTo(["Fund", "Currency", "Crypto"]), "parts go by their value at the end");

            for (var day = 0; day < set.Days.Count; day++)
                Assert.That(set.Parts.Sum(part => part.Values![day]), Is.EqualTo(set.Totals[day]), "the parts of each day sum to the selection");

            Assert.That(set.Parts.Single(static part => string.Equals(part.Key, "Crypto", StringComparison.Ordinal)).Values, Is.EqualTo([0m, 160m, 160m]));
        }
    }

    [Test]
    public void TheSameIsinInTwoPortfoliosIsOnePartNamedByTheAssetWithAName()
    {
        var set = Allocation.ByAssets(Assets, Prices, Transactions, new HashSet<Guid> { Main, Second }, AssetKey.Of, from: null, Day("2026-01-07"));
        var fund = set.Parts.Single(static part => string.Equals(part.Key, "isin-IE0000000001", StringComparison.Ordinal));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fund.Value, Is.EqualTo(7 * 120m));
            Assert.That(fund.Asset?.Name, Is.EqualTo("Example Fund"));
        }
    }

    [Test]
    public void APartIsOnlyWhatTheSelectedPortfoliosHold()
    {
        var set = Allocation.ByPortfolios(
            Assets,
            Prices,
            Transactions,
            new HashSet<Guid> { Main },
            [Group("both", Main, Second), Group("outside", Outside)],
            from: null,
            Day("2026-01-07"));

        Assert.That(set.Parts.Select(static part => (part.Key, part.Value)), Is.EqualTo([("both", 400m + 600m + 160m)]), "only the selected portfolio counts, a group without one is no part");
    }

    [Test]
    public void APortfolioInTwoGroupsCountsInEachAndTheRestIsNotSummed()
    {
        var groups = Enumerable.Range(0, Allocation.SeriesLimit + 1)
            .Select(static index => Group("tag" + index.ToString(CultureInfo.InvariantCulture), Main))
            .Append(Group("second", Second))
            .ToArray();

        var set = Allocation.ByPortfolios(Assets, Prices, Transactions, new HashSet<Guid> { Main, Second }, groups, from: null, Day("2026-01-07"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Parts, Has.Count.EqualTo(Allocation.SeriesLimit + 2));
            Assert.That(set.Parts.Take(Allocation.SeriesLimit).All(static part => part.Values is not null), Is.True);
            Assert.That(set.Parts.Skip(Allocation.SeriesLimit).All(static part => part.Values is null), Is.True, "only the first parts carry their days");
            Assert.That(set.Other, Is.Null, "overlapping parts do not sum");
        }
    }

    [Test]
    public void ThePartsPastTheLimitAreSummedDayByDay()
    {
        Guid[] portfolioIds = [.. Enumerable.Range(0, Allocation.SeriesLimit + 2).Select(static _ => Guid.CreateVersion7())];
        HistoryTransaction[] transactions = [.. portfolioIds.Select(static (portfolioId, index) => Transaction(portfolioId, "2026-01-05", TransactionKind.Deposit, (Czk, 100 - index)))];
        AllocationGroup[] groups = [.. portfolioIds.Select(static portfolioId => Group(portfolioId.ToString(), portfolioId)), Group("empty", Guid.CreateVersion7())];

        var set = Allocation.ByPortfolios(Assets, Prices, transactions, portfolioIds.ToHashSet(), groups, from: null, Day("2026-01-06"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Parts, Has.Count.EqualTo(Allocation.SeriesLimit + 2), "a group with no value on any day is no part");
            Assert.That(set.Other, Is.EqualTo([92m + 91m, 92m + 91m]), "the two smallest parts, beyond the limit");
        }
    }

    [Test]
    public void ARangeStartsAtItsFromAndAPartSoldBeforeItsEndKeepsItsDays()
    {
        var transactions = Transactions.Append(Sell(Main, "2026-01-07", Coin, 2, 170)).ToArray();

        var set = Allocation.ByAssets(Assets, Prices, transactions, new HashSet<Guid> { Main }, static asset => asset.Kind.ToString(), Day("2026-01-06"), Day("2026-01-07"));
        var coin = set.Parts.Single(static part => string.Equals(part.Key, "Crypto", StringComparison.Ordinal));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.Days, Is.EqualTo([Day("2026-01-06"), Day("2026-01-07")]));
            Assert.That(coin.Value, Is.Zero);
            Assert.That(coin.Values, Is.EqualTo([160m, 0m]));
            Assert.That(set.Parts[^1], Is.SameAs(coin), "a part worth nothing at the end goes last");
        }
    }

    [Test]
    public void AnAssetWithoutAPriceCountsZeroAndIsReported()
    {
        var transactions = Transactions.Append(Transaction(Main, "2026-01-06", TransactionKind.TransferIn, (Unpriced, 1))).ToArray();

        var set = Allocation.ByAssets(Assets, Prices, transactions, new HashSet<Guid> { Main }, AssetKey.Of, from: null, Day("2026-01-07"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(set.AssetsWithoutPrice, Is.EqualTo([Unpriced]));
            Assert.That(set.Parts.Select(static part => part.Asset?.Id), Does.Not.Contain(Unpriced));
        }
    }

    [Test]
    public void ACashOverdraftIsANegativePart()
    {
        HistoryTransaction[] transactions = [Buy(Main, "2026-01-05", Fund, 2, 300)];

        var set = Allocation.ByAssets(Assets, Prices, transactions, new HashSet<Guid> { Main }, static asset => asset.Kind.ToString(), from: null, Day("2026-01-05"));

        Assert.That(set.Parts.Select(static part => (part.Key, part.Value)), Is.EqualTo([("Fund", 200m), ("Currency", -300m)]));
    }

    private static AllocationGroup Group(string key, params Guid[] portfolioIds)
    {
        return new AllocationGroup(key, portfolioIds.ToHashSet());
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
            [.. entries.Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity))]);
    }

    private static HistoryTransaction Buy(Guid portfolioId, string day, Guid assetId, decimal quantity, decimal paid)
    {
        return Transaction(portfolioId, day, TransactionKind.Buy, (Czk, -paid), (assetId, quantity));
    }

    private static HistoryTransaction Sell(Guid portfolioId, string day, Guid assetId, decimal quantity, decimal received)
    {
        return Transaction(portfolioId, day, TransactionKind.Sell, (assetId, -quantity), (Czk, received));
    }
}
