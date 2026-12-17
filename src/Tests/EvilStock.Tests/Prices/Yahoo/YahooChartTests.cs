using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Yahoo;

namespace EvilBrains.EvilStock.Tests.Prices.Yahoo;

public class YahooChartTests
{
    [Test]
    public void ABarBelongsToTheExchangesDayAndAMissingCloseIsLeftOut()
    {
        // 2026-01-04 23:30 UTC is 2026-01-05 at +1 h; the second bar has no close; the last two share a day.
        var chart = YahooChart.Read(Response(new YahooChartMeta("EUR", 3600), [1767569400, 1767686400, 1767772800, 1767780000], [58.970001220703125m, null, 59.1m, 59.2m]));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(chart.Currency, Is.EqualTo("EUR"));
            Assert.That(chart.Closes, Is.EqualTo([new DayClose(new DateOnly(2026, 1, 5), 58.970001m), new DayClose(new DateOnly(2026, 1, 7), 59.2m)]));
            Assert.That(chart.Splits, Is.Empty);
        }
    }

    [Test]
    public void ACloseBelowOneKeepsSixPlacesPastItsLeadingZeros()
    {
        var chart = YahooChart.Read(Response(new YahooChartMeta("USD", 0), [1767686400, 1767772800, 1767859200], [0.000007400000185953104m, 0.0000003m, 0.123456789m]));

        Assert.That(chart.Closes.Select(static close => close.Close), Is.EqualTo([0.0000074m, 0.0000003m, 0.123457m]));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void ACloseThatIsNoPriceThrows(decimal close)
    {
        var response = Response(new YahooChartMeta("EUR", 0), [1767686400], [close]);

        Assert.That(() => YahooChart.Read(response), Throws.InstanceOf<FormatException>());
    }

    [Test]
    public void ASummerBarBelongsToItsDayUnderAWinterOffset()
    {
        // 2026-07-14 00:00 in Berlin is 2026-07-13 22:00 UTC; the answer came in winter with the offset +1 h.
        var chart = YahooChart.Read(Response(new YahooChartMeta("EUR", 3600, "Europe/Berlin"), [1783980000], [10]));

        Assert.That(chart.Closes.Single().Day, Is.EqualTo(new DateOnly(2026, 7, 14)));
    }

    [Test]
    public void ClosesBeforeASplitAreMultipliedBackByItsRatio()
    {
        // Splits 3:1 on 2026-01-07 and 2:1 on 2026-01-08 in New York; Yahoo divides the earlier closes by both.
        var result = new YahooChartResult(
            new YahooChartMeta("USD", -18000, "America/New_York"),
            new YahooIndicators([new YahooQuote([10m, 20m, 30m])]),
            [1767709800, 1767796200, 1767882600],
            new YahooEvents(new Dictionary<string, YahooSplit>(StringComparer.Ordinal)
            {
                ["1767796200"] = new YahooSplit(1767796200, 3, 1),
                ["1767882600"] = new YahooSplit(1767882600, 2, 1),
            }));

        var chart = YahooChart.Read(new YahooChartResponse(new YahooChartBody([result])));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(chart.Closes.Select(static close => close.Close), Is.EqualTo([60m, 40m, 30m]));
            Assert.That(chart.Splits, Is.EqualTo([new StockSplit(new DateOnly(2026, 1, 7), 3), new StockSplit(new DateOnly(2026, 1, 8), 2)]));
        }
    }

    [Test]
    public void ARangeWithoutTradingIsEmpty()
    {
        var chart = YahooChart.Read(new YahooChartResponse(new YahooChartBody([new YahooChartResult(new YahooChartMeta("USD", -18000), new YahooIndicators([new YahooQuote()]))])));

        Assert.That(chart.Closes, Is.Empty);
    }

    [Test]
    public void PenceArePounds()
    {
        var chart = YahooChart.Read(Response(new YahooChartMeta("GBp", 0, "Europe/London"), [1767686400], [1234.5m]));

        Assert.That((chart.Currency, chart.Closes.Single().Close), Is.EqualTo(("GBP", 12.345m)));
    }

    [Test]
    public void AnAnswerWithoutOptionalPartsDeserializesAndOneWithoutACurrencyFails()
    {
        const string answer = """
            {"chart":{"result":[{
              "meta":{"currency":"USD","symbol":"X","gmtoffset":-18000,"exchangeTimezoneName":"America/New_York"},
              "timestamp":[1767709800],
              "indicators":{"quote":[{"close":[10.5],"open":[10]}],"adjclose":[{"adjclose":[10.4]}]}
            }],"error":null}}
            """;

        var chart = YahooChart.Read(JsonSerializer.Deserialize<YahooChartResponse>(answer, SourceJson.Options)!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(chart.Closes, Is.EqualTo([new DayClose(new DateOnly(2026, 1, 6), 10.5m)]));
            Assert.That(static () => JsonSerializer.Deserialize<YahooChartResponse>(answer.Replace("\"currency\":\"USD\",", "", StringComparison.Ordinal), SourceJson.Options), Throws.InstanceOf<JsonException>());
        }
    }

    [TestCase("ETF", "Example World UCITS ETF USD", "Example World", "Example World UCITS ETF USD")]
    [TestCase("EQUITY", " ", "Example Corp", "Example Corp")]
    [TestCase("CRYPTOCURRENCY", "Example Coin USD", "Example Coin USD", "Example Coin")]
    [TestCase("EQUITY", null, null, null)]
    public void TheNameIsTheLongOneOrTheShortOneAndACoinsDropsItsQuoteCurrency(string type, string? longName, string? shortName, string? name)
    {
        var chart = YahooChart.Read(Response(new YahooChartMeta("USD", 0, InstrumentType: type, LongName: longName, ShortName: shortName), [1767686400], [10]));

        Assert.That(chart.Name, Is.EqualTo(name));
    }

    private static YahooChartResponse Response(YahooChartMeta meta, long[] timestamps, decimal?[] closes)
    {
        return new YahooChartResponse(new YahooChartBody([new YahooChartResult(meta, new YahooIndicators([new YahooQuote(closes)]), timestamps)]));
    }
}
