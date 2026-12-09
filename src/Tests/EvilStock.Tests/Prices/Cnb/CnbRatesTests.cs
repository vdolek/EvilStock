using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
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

    [TestCase("", 1, 24)]
    [TestCase("EUR", 0, 24)]
    [TestCase("EUR", 1, 0)]
    public void ARateThatIsNoRateThrows(string code, decimal amount, decimal rate)
    {
        var response = new CnbRatesResponse([new CnbRateResponse(code, Day, amount, rate)]);

        Assert.That(() => CnbRates.Read(response), Throws.InstanceOf<FormatException>());
    }
}
