using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

public class CryptoPricesTests
{
    [TestCase("BTC", PriceSource.Binance, "BTCUSDT")]
    [TestCase("POL", PriceSource.Binance, "POLUSDT")]
    [TestCase("MATIC", PriceSource.Yahoo, "POL28321-USD")]
    [TestCase("MKR", PriceSource.Yahoo, "MKR-USD")]
    [TestCase("ONDO", PriceSource.Yahoo, "ONDO-USD")]
    [TestCase("TON", PriceSource.Yahoo, "GRAM-USD")]
    [TestCase("WAXL", PriceSource.Yahoo, "AXL17799-USD")]
    public void ACoinIsPricedOnBinanceAgainstUsdtExceptTheListedOnes(string coin, PriceSource source, string symbol)
    {
        Assert.That(CryptoPrices.Symbol(coin), Is.EqualTo(new CryptoPriceSymbol(source, symbol)));
    }
}
