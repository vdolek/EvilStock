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
            new YahooSearchQuote("SMWB", QuoteType: "EQUITY", LongName: "Similarweb Ltd.", ShortName: "Similarweb", ExchDisp: "NYSE"),
            new YahooSearchQuote("SMWB", QuoteType: "EQUITY", LongName: "Similarweb Ltd.", ExchDisp: "NYSE"),
            new YahooSearchQuote("SMWB-USD", QuoteType: "CRYPTOCURRENCY", LongName: "Coin", ExchDisp: "CCC"),
            new YahooSearchQuote("63X.F", QuoteType: "EQUITY", ShortName: "  SimilarWeb Ltd.   R ", ExchDisp: "Frankfurt"),
            new YahooSearchQuote("BAD SYMBOL", QuoteType: "EQUITY", LongName: "Bad"),
            new YahooSearchQuote("NONAME", QuoteType: "EQUITY"),
        ]);

        StockOffer[] expected =
        [
            new StockOffer("SMWB", "Similarweb Ltd.", "NYSE"),
            new StockOffer("63X.F", "SimilarWeb Ltd.   R", "Frankfurt"),
            new StockOffer("NONAME", "NONAME", Exchange: null),
        ];

        Assert.That(StockOffers.Read(response), Is.EqualTo(expected));
    }

    [Test]
    public void TheOffersStopAtTheirMaximum()
    {
        var response = new YahooSearchResponse([.. Enumerable.Range(0, 12).Select(static index => new YahooSearchQuote("S" + index.ToString(CultureInfo.InvariantCulture), QuoteType: "EQUITY", LongName: "Stock"))]);

        Assert.That(StockOffers.Read(response), Has.Count.EqualTo(StockOffers.MaxCount));
    }

    [TestCase(" smwb ", "SMWB")]
    [TestCase("brk-b", "BRK-B")]
    [TestCase("^gspc", "^GSPC")]
    [TestCase("63x.f", "63X.F")]
    [TestCase("", null)]
    [TestCase("SMWB X", null)]
    [TestCase("SMWB/", null)]
    [TestCase("..", null)]
    [TestCase("-X", null)]
    [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456", null)]
    public void ASymbolIsTrimmedInCapitalsAndHoldsOnlyItsCharacters(string symbol, string? expected)
    {
        Assert.That(StockSymbol.ParseOrDefault(symbol), Is.EqualTo(expected));
    }
}
