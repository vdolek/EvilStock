using EvilBrains.EvilStock.Domain.Trezor;

namespace EvilBrains.EvilStock.Business.Crypto;

/// <summary>
/// The pages of the blockchain transactions that a Trezor export or a chain download recorded.
/// </summary>
internal static class ExplorerLinks
{
    /// <summary>
    /// The page of the transaction in the content, or none where the content names no transaction or the coin no chain.
    /// </summary>
    public static string? TransactionUrl(string symbol, string? content)
    {
        return CryptoTransferPairing.TransactionId(content) is { } transactionId
            ? BlockExplorer.TransactionUrl(symbol, transactionId)?.AbsoluteUri
            : null;
    }
}
