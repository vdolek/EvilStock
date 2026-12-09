using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

public class CnbRatesTests
{
    private static readonly DateOnly Day = new(2026, 1, 2);

    [Test]
    public void ARateIsPerOneUnit()
    {
        var rates = CnbRates.Read(new CnbRatesResponse([new CnbRateResponse("EUR", Day, 1, 24.170m), new CnbRateResponse("JPY", Day, 100, 13.512m)]));

        Assert.That(rates, Is.EqualTo([new CnbRate("EUR", Day, 24.170m), new CnbRate("JPY", Day, 0.13512m)]));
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
