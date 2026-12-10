using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

public class CryptoPricesTests
{
    [TestCase("BTC", "BTC-USD")]
    [TestCase("GRAM", "GRAM-USD")]
    [TestCase("MATIC", "POL28321-USD")]
    [TestCase("POL", "POL28321-USD")]
    [TestCase("PEPE", "PEPE24478-USD")]
    [TestCase("WAXL", "AXL17799-USD")]
    [TestCase("TON", null)]
    [TestCase("XYZ", null)]
    public void ACoinHasItsListedYahooSymbolAndNoOtherIsDerived(string coin, string? symbol)
    {
        Assert.That(CryptoPrices.YahooSymbolOrDefault(coin), Is.EqualTo(symbol));
    }
}
