using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

namespace EvilBrains.EvilStock.Business.Wallets.Bitcoin;

/// <summary>
/// Reads a native SegWit account from its zpub: the receiving and the change addresses until 20 unused ones in a row,
/// and the new transactions of each used one. Only the derived addresses leave the application.
/// </summary>
internal sealed class BitcoinReader(IMempoolClient client) : IWalletReader
{
    private const int Gap = 20;

    private const int PageSize = 25;

    // Far beyond any wallet; a source that reports every address used is broken.
    private const uint MaxIndex = 10_000;

    public WalletNetwork Network => WalletNetwork.Bitcoin;

    public async Task<WalletRead> Read(string address, string? cursor, CancellationToken token)
    {
        var account = WalletAddressFormat.BitcoinAccountKey(address);
        var booked = cursor is null ? [] : JsonSerializer.Deserialize<BitcoinCursor>(cursor)!.Counts;
        var used = new Dictionary<string, MempoolStats>(StringComparer.Ordinal);

        foreach (var change in (bool[])[false, true])
        {
            var unused = 0;

            for (var index = 0u; unused < Gap; index++)
            {
                if (index >= MaxIndex)
                    throw new FormatException("The account uses more addresses than any wallet.");

                var derived = WalletAddressFormat.BitcoinAddress(account, change, index);
                var stats = (await client.GetAddress(derived, token)).ChainStats;

                if (stats.TxCount == 0)
                {
                    unused++;

                    continue;
                }

                unused = 0;
                used[derived] = stats;
            }
        }

        var transactions = new List<MempoolTransaction>();

        foreach (var (own, stats) in used)
        {
            var known = booked.GetValueOrDefault(own);

            // A count below the booked one means the chain reorganised; the address is read again whole.
            var unread = stats.TxCount >= known ? stats.TxCount - known : stats.TxCount;

            transactions.AddRange(await this.ListNewest(own, unread, token));
        }

        var balance = used.Values.Sum(BitcoinBooking.Balance);
        var counts = used.ToDictionary(static pair => pair.Key, static pair => pair.Value.TxCount, StringComparer.Ordinal);

        return new WalletRead(
            BitcoinBooking.Book(transactions, used.Keys.ToHashSet(StringComparer.Ordinal)),
            [new CoinBalance(BitcoinBooking.Coin, balance)],
            JsonSerializer.Serialize(new BitcoinCursor(counts)));
    }

    /// <summary>
    /// The newest <paramref name="count"/> transactions of an address, or all it has.
    /// </summary>
    private async Task<List<MempoolTransaction>> ListNewest(string address, int count, CancellationToken token)
    {
        var transactions = new List<MempoolTransaction>();

        while (transactions.Count < count)
        {
            var page = await client.ListTransactions(address, transactions.Count == 0 ? null : transactions[^1].Txid, token);

            if (page.Exists(static transaction => transaction.Txid.Length != 64 || !transaction.Txid.All(char.IsAsciiHexDigitLower)))
                throw new FormatException("A transaction id is not 64 hexadecimal digits.");

            transactions.AddRange(page);

            if (page.Count < PageSize)
                break;
        }

        return transactions.Count > count ? transactions[..count] : transactions;
    }
}
