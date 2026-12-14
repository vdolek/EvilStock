namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// The pages of blockchain transactions in a public explorer, by the coin of the transfer.
/// </summary>
public static class BlockExplorer
{
    private static readonly Dictionary<string, string> Pages = new(StringComparer.Ordinal)
    {
        ["BTC"] = "https://mempool.space/tx/",
        ["ETH"] = "https://etherscan.io/tx/",
        ["WEPE"] = "https://etherscan.io/tx/",
        ["BNB"] = "https://bscscan.com/tx/",
        ["COAI"] = "https://bscscan.com/tx/",
        ["SOL"] = "https://solscan.io/tx/",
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
