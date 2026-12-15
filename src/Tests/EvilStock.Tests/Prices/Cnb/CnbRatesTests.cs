using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;

namespace EvilBrains.EvilStock.Tests.Prices.Cnb;

public class CnbRatesTests
{
    private static readonly DateOnly Day = new(2026, 1, 2);

    [Test]
    public void ARateIsPerOneUnit()
    {
        var rates = CnbRates.Read(new CnbRatesResponse([new CnbRateResponse("EUR", Day, 1, 24.170m), new CnbRateResponse("JPY", Day, 100, 13.512m)]));

        Assert.That(rates, Is.EqualTo([new CnbRate("EUR", Day, 24.170m), new CnbRate("JPY", Day, 0.13512m)]));
    }

    [Test]
    public void AnAnswerOfTheCnbDeserializes()
    {
        const string answer = """
            {"rates":[{"validFor":"2026-01-02","order":1,"country":"Japan","currency":"yen","amount":100,"currencyCode":"JPY","rate":13.512}]}
            """;

        var rates = CnbRates.Read(JsonSerializer.Deserialize<CnbRatesResponse>(answer, SourceJson.Options)!);

        Assert.That(rates, Is.EqualTo([new CnbRate("JPY", Day, 0.13512m)]));
    }

    [TestCase(null, null, "2024-05-27", "2024-06-03", true, TestName = "A first download stores the years before the failed one")]
    [TestCase(null, null, "2024-05-27", "2026-03-10", false, TestName = "A first download stores nothing past the failed year")]
    [TestCase("2024-06-03", "2024-12-02", "2024-11-25", "2026-03-10", false, TestName = "A continued download stores nothing past the failed year")]
    [TestCase("2026-06-01", "2026-12-01", "2023-05-25", "2024-06-03", false, TestName = "A download of older history stores nothing below the failed year")]
    [TestCase("2026-06-01", "2026-12-01", "2023-05-25", "2026-12-02", true, TestName = "A download of older history stores the days after the stored ones")]
    [TestCase("2025-01-02", "2026-01-02", "2025-12-26", "2026-01-05", true, TestName = "A failed year already stored holds nothing back")]
    [TestCase(null, null, "2026-01-01", "2026-03-10", true, TestName = "A failed year before the download holds nothing back")]
    public void ARateIsStoredOnlyWhereTheFailedYearLeavesNoDayMissingBetweenTheStoredOnes(string? first, string? last, string from, string day, bool isStored)
    {
        var stored = first is null || last is null ? null : new StoredPriceRange(Guid.Empty, DateOnly.Parse(first, CultureInfo.InvariantCulture), DateOnly.Parse(last, CultureInfo.InvariantCulture));

        Assert.That(CnbRates.IsStored(DateOnly.Parse(day, CultureInfo.InvariantCulture), [2025], DateOnly.Parse(from, CultureInfo.InvariantCulture), stored), Is.EqualTo(isStored));
    }

    [TestCase("", 1, 24)]
    [TestCase("EUR", 0, 24)]
    [TestCase("EUR", 1, 0)]
    public void ARateThatIsNoRateThrows(string code, decimal amount, decimal rate)
    {
        var response = new CnbRatesResponse([new CnbRateResponse(code, Day, amount, rate)]);

        Assert.That(() => CnbRates.Read(response), Throws.InstanceOf<FormatException>());
    }
}
