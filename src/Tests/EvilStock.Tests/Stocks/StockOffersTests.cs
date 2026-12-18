using EvilBrains.EvilStock.Domain.Prices.Yahoo;
using EvilBrains.EvilStock.Domain.Stocks;

namespace EvilBrains.EvilStock.Tests.Stocks;

public class StockOffersTests
{
    [Test]
    public void TheOffersAreTheEquitiesWithAValidSymbolEachOnceInTheSearchsOrder()
    {
        var response = new YahooSearchResponse(
        [
            new YahooSearchQuote("ACME", QuoteType: "EQUITY", LongName: "Acme Corp.", ShortName: "Acme", ExchDisp: "NYSE"),
            new YahooSearchQuote("ACME", QuoteType: "EQUITY", LongName: "Acme Corp.", ExchDisp: "NYSE"),
            new YahooSearchQuote("ACME-USD", QuoteType: "CRYPTOCURRENCY", LongName: "Coin", ExchDisp: "CCC"),
            new YahooSearchQuote("ACM.F", QuoteType: "EQUITY", ShortName: "  AcmeCorp Ltd.   R ", ExchDisp: "Frankfurt"),
            new YahooSearchQuote("BAD SYMBOL", QuoteType: "EQUITY", LongName: "Bad"),
            new YahooSearchQuote("NONAME", QuoteType: "EQUITY"),
        ]);

        StockOffer[] expected =
        [
            new StockOffer("ACME", "Acme Corp.", "NYSE"),
            new StockOffer("ACM.F", "AcmeCorp Ltd.   R", "Frankfurt"),
            new StockOffer("NONAME", "NONAME", Exchange: null),
        ];

        Assert.That(StockOffers.Read(response), Is.EqualTo(expected));
    }

    [Test]
    public void TheOffersStopAtTheirMaximum()
    {
        var response = new YahooSearchResponse(Enumerable.Range(0, 12).Select(static index => new YahooSearchQuote("S" + index.ToString(CultureInfo.InvariantCulture), QuoteType: "EQUITY", LongName: "Stock")).ToArray());

        Assert.That(StockOffers.Read(response), Has.Count.EqualTo(StockOffers.MaxCount));
    }

    [TestCase(" acme ", "ACME")]
    [TestCase("brk-b", "BRK-B")]
    [TestCase("^gspc", "^GSPC")]
    [TestCase("acm.f", "ACM.F")]
    [TestCase("", null)]
    [TestCase("ACME X", null)]
    [TestCase("ACME/", null)]
    [TestCase("..", null)]
    [TestCase("-X", null)]
    [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456", null)]
    public void ASymbolIsTrimmedInCapitalsAndHoldsOnlyItsCharacters(string symbol, string? expected)
    {
        Assert.That(StockSymbol.ParseOrDefault(symbol), Is.EqualTo(expected));
    }
}
