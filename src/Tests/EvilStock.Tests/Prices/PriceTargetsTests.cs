using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

public class PriceTargetsTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Eur = Guid.CreateVersion7();

    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly Guid Unpriced = Guid.CreateVersion7();

    private static readonly Guid Unheld = Guid.CreateVersion7();

    private static readonly DateOnly FirstEntry = new(2026, 3, 10);

    private static readonly PricedAsset[] Assets =
    [
        new(Czk, QuoteAssetId: null, PriceSource.None, PriceSymbol: null, "CZK", Isin: null, QuoteSymbol: null),
        new(Eur, Czk, PriceSource.Cnb, "EUR", "EUR", Isin: null, "CZK"),
        new(Fund, Eur, PriceSource.Yahoo, "FUND.DE", "FUND GY", Isin: null, "EUR"),
        new(Unpriced, Czk, PriceSource.None, PriceSymbol: null, "XYZ", Isin: null, "CZK"),
        new(Unheld, Czk, PriceSource.Yahoo, PriceSymbol: null, "OTHER", Isin: null, "CZK"),
    ];

    [Test]
    public void AHeldAssetAndItsQuotesStartAWeekBeforeTheFirstEntry()
    {
        var targets = PriceTargets.List([new AssetFirstDay(Fund, FirstEntry), new AssetFirstDay(Unpriced, FirstEntry)], [], Assets);

        Assert.That(
            targets.Select(static target => (target.AssetId, target.From)),
            Is.EqualTo([(Eur, new DateOnly(2025, 12, 25)), (Fund, new DateOnly(2026, 3, 3))]),
            "neither an asset no source prices, nor one never held, nor the koruna; a currency rate from 1 January");
    }

    [Test]
    public void TheHolderOfAnAssetNeedsItsQuotesToo()
    {
        var fundHolder = Guid.CreateVersion7();
        var eurHolder = Guid.CreateVersion7();

        var holders = PriceTargets.Holders([new AssetHolder(Fund, fundHolder), new AssetHolder(Eur, eurHolder)], Assets);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(holders[Fund], Is.EquivalentTo([fundHolder]));
            Assert.That(holders[Eur], Is.EquivalentTo([fundHolder, eurHolder]), "the fund is quoted in euros");
            Assert.That(holders.ContainsKey(Unheld), Is.False);
        }
    }

    [Test]
    public void AStoredHistoryContinuesAWeekBeforeItsLastDay()
    {
        var targets = PriceTargets.List([new AssetFirstDay(Fund, FirstEntry)], [new StoredPriceRange(Fund, FirstEntry, new DateOnly(2026, 4, 1))], Assets);

        Assert.That(targets.Single(static target => target.AssetId == Fund).From, Is.EqualTo(new DateOnly(2026, 3, 25)));
    }

    [Test]
    public void AnEntryBeforeTheStoredHistoryDownloadsItWhole()
    {
        var targets = PriceTargets.List([new AssetFirstDay(Fund, FirstEntry)], [new StoredPriceRange(Fund, new DateOnly(2026, 3, 20), new DateOnly(2026, 4, 1))], Assets);

        Assert.That(targets.Single(static target => target.AssetId == Fund).From, Is.EqualTo(new DateOnly(2026, 3, 3)));
    }
}
