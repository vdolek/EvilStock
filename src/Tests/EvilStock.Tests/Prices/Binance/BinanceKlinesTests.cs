using System.Text.Json;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Binance;

namespace EvilBrains.EvilStock.Tests.Prices.Binance;

public class BinanceKlinesTests
{
    [Test]
    public void ACandleIsTheCloseOfItsUtcDay()
    {
        var closes = BinanceKlines.Read(Klines("""[[1767225600000,"1.5","2","1","1.75000000","10",1767311999999],[1767312000000,"1.75","2","1","1.80000000","10",1767398399999]]"""));

        Assert.That(closes, Is.EqualTo([new DayClose(new DateOnly(2026, 1, 1), 1.75m), new DayClose(new DateOnly(2026, 1, 2), 1.8m)]));
    }

    [TestCase("""[["1767225600000","1","2","1","1.75","10"]]""")]
    [TestCase("""[[1767225600000,"1","2","1",1.75,"10"]]""")]
    [TestCase("""[[1767225600000,"1","2","1","-1","10"]]""")]
    [TestCase("""[[1767225600000,"1","2","1"]]""")]
    public void ACandleWithoutAnOpeningOrAPriceIsAFormatError(string json)
    {
        Assert.That(() => BinanceKlines.Read(Klines(json)), Throws.InstanceOf<FormatException>());
    }

    private static List<List<JsonElement>> Klines(string json)
    {
        return JsonSerializer.Deserialize<List<List<JsonElement>>>(json)!;
    }
}
