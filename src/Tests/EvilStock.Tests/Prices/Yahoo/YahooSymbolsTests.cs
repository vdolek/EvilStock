using EvilBrains.EvilStock.Domain.Prices.Yahoo;

namespace EvilBrains.EvilStock.Tests.Prices.Yahoo;

public class YahooSymbolsTests
{
    [TestCase("ABC_US_EQ", "ABC")]
    [TestCase("ABCl_EQ", "ABC.L")]
    [TestCase("ABCd_EQ", "ABC.DE")]
    [TestCase("ABC_EQ", "ABC_EQ")]
    [TestCase("EXW1.DE", "EXW1.DE")]
    public void ATrading212TickerGivesItsListingAndAnyOtherSymbolItself(string symbol, string expected)
    {
        Assert.That(YahooSymbols.Candidates(symbol, ["X.L"]), Is.EqualTo(["X.L", expected]), "the search offers come first");
    }
}
