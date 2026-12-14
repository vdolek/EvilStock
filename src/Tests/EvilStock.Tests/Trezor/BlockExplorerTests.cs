using EvilBrains.EvilStock.Domain.Trezor;

namespace EvilBrains.EvilStock.Tests.Trezor;

public class BlockExplorerTests
{
    [TestCase("BTC", "ab12", "https://mempool.space/tx/ab12")]
    [TestCase("WEPE", "0xab12", "https://etherscan.io/tx/0xab12")]
    [TestCase("COAI", "0xab12", "https://bscscan.com/tx/0xab12")]
    [TestCase("SOL", "Ab12", "https://solscan.io/tx/Ab12")]
    [TestCase("XRP", "AB12", "https://xrpscan.com/tx/AB12")]
    public void ACoinOfAKnownChainLinksItsTransaction(string symbol, string transactionId, string url)
    {
        Assert.That(BlockExplorer.TransactionUrl(symbol, transactionId)?.AbsoluteUri, Is.EqualTo(url));
    }

    [TestCase("ARB", "0xab12")]
    [TestCase("BTC", "")]
    [TestCase("BTC", "ab/../12")]
    [TestCase("BTC", "ab?x=1")]
    public void AnUnknownCoinOrAnIdentifierOfOtherCharactersLinksNothing(string symbol, string transactionId)
    {
        Assert.That(BlockExplorer.TransactionUrl(symbol, transactionId), Is.Null);
    }
}
