using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

public class YahooChartTests
{
    [Test]
    public void ABarBelongsToTheExchangesDayAndAMissingCloseIsLeftOut()
    {
        // 2026-01-04 23:30 UTC is 2026-01-05 in Berlin; the second bar has no close; the last two share a day.
        const string json = """
            {"chart":{"result":[{
              "meta":{"currency":"EUR","symbol":"EXW1.DE","gmtoffset":3600},
              "timestamp":[1767569400,1767686400,1767772800,1767780000],
              "indicators":{"quote":[{"close":[58.970001220703125,null,59.1,59.2]}],"adjclose":[{"adjclose":[1,1,1,1]}]}
            }],"error":null}}
            """;

        var chart = YahooChart.Parse(json);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(chart.Currency, Is.EqualTo("EUR"));
            Assert.That(chart.Closes, Is.EqualTo([new DayClose(new DateOnly(2026, 1, 5), 58.970001m), new DayClose(new DateOnly(2026, 1, 7), 59.2m)]));
            Assert.That(chart.SplitDay, Is.Null);
        }
    }

    [TestCase("0")]
    [TestCase("-1")]
    public void ACloseThatIsNoPriceThrows(string close)
    {
        var json = """{"chart":{"result":[{"meta":{"currency":"EUR","gmtoffset":0},"timestamp":[1767686400],"indicators":{"quote":[{"close":[""" + close + "]}]}}]}}";

        Assert.That(() => YahooChart.Parse(json), Throws.InstanceOf<FormatException>());
    }

    [Test]
    public void ASummerBarBelongsToItsDayUnderAWinterOffset()
    {
        // 2026-07-14 00:00 in Berlin is 2026-07-13 22:00 UTC; the answer came in winter with the offset +1 h.
        const string json = """
            {"chart":{"result":[{
              "meta":{"currency":"EUR","symbol":"X.DE","gmtoffset":3600,"exchangeTimezoneName":"Europe/Berlin"},
              "timestamp":[1783980000],
              "indicators":{"quote":[{"close":[10]}]}
            }],"error":null}}
            """;

        var chart = YahooChart.Parse(json);

        Assert.That(chart.Closes.Single().Day, Is.EqualTo(new DateOnly(2026, 7, 14)));
    }

    [Test]
    public void ASplitIsReportedAndARangeWithoutTradingIsEmpty()
    {
        const string json = """
            {"chart":{"result":[{
              "meta":{"currency":"USD","symbol":"X","gmtoffset":-18000,"exchangeTimezoneName":"America/New_York"},
              "indicators":{"quote":[{}]},
              "events":{"splits":{"1767686400":{"date":1767686400,"numerator":2,"denominator":1}}}
            }],"error":null}}
            """;

        var chart = YahooChart.Parse(json);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(chart.Closes, Is.Empty);
            Assert.That(chart.SplitDay, Is.EqualTo(new DateOnly(2026, 1, 6)));
        }
    }
}
