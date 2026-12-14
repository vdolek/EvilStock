namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// The pages of blockchain transactions in a public explorer, by the coin of the transfer.
/// </summary>
public static class BlockExplorer
{
    private const string Ethereum = "https://etherscan.io/tx/";

    private const string BnbSmartChain = "https://bscscan.com/tx/";

    private const string Polygon = "https://polygonscan.com/tx/";

    // A token of several chains has no link.
    private static readonly Dictionary<string, string> Pages = new(StringComparer.Ordinal)
    {
        ["AAVE"] = Ethereum,
        ["ADA"] = "https://cardanoscan.io/transaction/",
        ["BNB"] = BnbSmartChain,
        ["BTC"] = "https://mempool.space/tx/",
        ["COAI"] = BnbSmartChain,
        ["DOGE"] = "https://blockchair.com/dogecoin/transaction/",
        ["ETH"] = Ethereum,
        ["LINK"] = Ethereum,
        ["MATIC"] = Polygon,
        ["MKR"] = Ethereum,
        ["ONDO"] = Ethereum,
        ["PEPE"] = Ethereum,
        ["POL"] = Polygon,
        ["SOL"] = "https://solscan.io/tx/",
        ["WEPE"] = Ethereum,
        ["XRP"] = "https://xrpscan.com/tx/",
    };

    /// <summary>
    /// The page of the transaction, or none for a coin with no known chain or an identifier that is not letters and
    /// digits.
    /// </summary>
    public static Uri? TransactionUrl(string symbol, string transactionId)
    {
        if (!Pages.TryGetValue(symbol, out var page) || transactionId.Length == 0 || !transactionId.All(char.IsAsciiLetterOrDigit))
            return null;

        return new Uri(page + transactionId);
    }
}
