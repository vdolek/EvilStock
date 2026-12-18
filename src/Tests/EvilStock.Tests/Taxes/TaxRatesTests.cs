using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Tests.Taxes;

public class TaxRatesTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Eur = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Eur, AssetKind.Currency, Czk, "EUR"),
    ];

    // The ČNB EUR rates of the last business day of each month of 2024.
    private static readonly HistoryPrice[] MonthEnds2024 =
    [
        Price("2024-01-31", 24.885m), Price("2024-02-29", 25.36m), Price("2024-03-28", 25.305m), Price("2024-04-30", 25.145m),
        Price("2024-05-31", 24.705m), Price("2024-06-28", 25.03m), Price("2024-07-31", 25.46m), Price("2024-08-30", 25.03m),
        Price("2024-09-30", 25.18m), Price("2024-10-31", 25.325m), Price("2024-11-29", 25.265m), Price("2024-12-31", 25.185m),
    ];

    [Test]
    public void TheUniformRateOfAClosedYearIsThePublishedOne()
    {
        var rates = new TaxRates(Assets, MonthEnds2024, Day("2026-06-01"));

        Assert.That(rates.Uniform(Eur, 2024), Is.EqualTo(new TaxUniformRate(25.16m, Provisional: false)), "the uniform EUR rate of 2024 the GFŘ published");
    }

    [Test]
    public void TheUniformRateOfTheCurrentYearAveragesTheMonthsEndedAndIsProvisional()
    {
        var rates = new TaxRates(Assets, MonthEnds2024, Day("2024-03-15"));

        Assert.That(rates.Uniform(Eur, 2024), Is.EqualTo(new TaxUniformRate(25.12m, Provisional: true)));
    }

    [Test]
    public void AYearWithoutTheRateOfAMonthEndHasNoUniformRate()
    {
        var rates = new TaxRates(Assets, MonthEnds2024[1..], Day("2026-06-01"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rates.Uniform(Eur, 2024), Is.Null);
            Assert.That(rates.Uniform(Eur, 2026), Is.Null, "no rate of 2026 at all");
        }
    }

    [Test]
    public void TheDailyRateIsTheLastPublishedAndTheKorunaIsOne()
    {
        var rates = new TaxRates(Assets, MonthEnds2024, Day("2026-06-01"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rates.Daily(Eur, Day("2024-03-31")), Is.EqualTo(25.305m), "the rate of the Thursday before Easter");
            Assert.That(rates.Daily(Eur, Day("2024-01-30")), Is.Null);
            Assert.That(rates.Daily(Czk, Day("2024-01-30")), Is.EqualTo(1m));
        }
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }

    private static HistoryPrice Price(string day, decimal close)
    {
        return new HistoryPrice(Eur, Day(day), close);
    }
}
