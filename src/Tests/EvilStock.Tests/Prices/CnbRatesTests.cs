using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

public class CnbRatesTests
{
    [Test]
    public void ARateIsPerOneUnit()
    {
        const string json = """
            {"rates":[
              {"validFor":"2026-01-02","order":1,"country":"EMU","currency":"euro","amount":1,"currencyCode":"EUR","rate":24.170},
              {"validFor":"2026-01-02","order":1,"country":"Japan","currency":"yen","amount":100,"currencyCode":"JPY","rate":13.512}
            ]}
            """;

        var rates = CnbRates.Parse(json);

        Assert.That(rates, Is.EqualTo([new CnbRate("EUR", new DateOnly(2026, 1, 2), 24.170m), new CnbRate("JPY", new DateOnly(2026, 1, 2), 0.13512m)]));
    }

    [Test]
    public void AnAnswerOfAnotherShapeThrows()
    {
        Assert.That(static () => CnbRates.Parse("""{"error":"x"}"""), Throws.InstanceOf<KeyNotFoundException>());
    }
}
