using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Ethereum;

namespace EvilBrains.EvilStock.Business.Wallets.Ethereum;

/// <summary>
/// Reads an Ethereum address from Blockscout: its transactions, the calls within them that pay it ether and the
/// transfers of the known tokens, from a day before the newest block the last download read on. Blockscout lists calls
/// and lists of one address at different moments; the day read again catches what it listed late.
/// </summary>
internal sealed class EthereumReader(IBlockscoutClient client) : IWalletReader
{
    // Far beyond any wallet; a source that pages on is broken.
    private const int MaxPages = 1_000;

    private const int MaxItems = 10_000;

    // About a day of blocks.
    private const long Window = 7_200;

    private const long MaxBlock = 10_000_000_000;

    private static readonly DateTimeOffset First = new(2015, 7, 30, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset Last = new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public WalletNetwork Network => WalletNetwork.Ethereum;

    public Task<string?> FindMissingSetting(CancellationToken token)
    {
        return Task.FromResult<string?>(null);
    }

    public async Task<WalletRead> Read(string address, string? cursor, CancellationToken token)
    {
        var last = BlockCursor.FromOrDefault(cursor);
        long? from = last is { } block ? Math.Max(0, block - Window) : null;
        var account = await client.GetAddress(address, token);
        var transactions = await this.List<BlockscoutTransaction>(address, BlockscoutList.Transactions, from, static item => new ListedItem(item.Hash, item.BlockNumber, item.Timestamp), token);
        var calls = await this.List<BlockscoutInternalTransaction>(address, BlockscoutList.InternalTransactions, from, static item => new ListedItem(item.TransactionHash, item.BlockNumber, item.Timestamp), token);
        var tokens = await this.List<BlockscoutTokenTransfer>(address, BlockscoutList.TokenTransfers, from, static item => new ListedItem(item.TransactionHash, item.BlockNumber, item.Timestamp), token);
        var held = await client.ListTokenBalances(address, token);

        var balances = new List<CoinBalance> { new(BlockscoutTransfers.Coin, EvmBooking.Quantity(account.CoinBalance ?? "0", 18)) };

        foreach (var known in KnownTokens.TokensOf(WalletNetwork.Ethereum))
        {
            var units = held.Where(balance => string.Equals(balance.Token.AddressHash, known.Contract, StringComparison.OrdinalIgnoreCase)).Select(static balance => balance.Value).FirstOrDefault() ?? "0";

            balances.Add(new CoinBalance(known.Coin, EvmBooking.Quantity(units, known.Decimals)));
        }

        var moves = EvmBooking.Book(address, BlockscoutTransfers.Transfers(transactions, calls, tokens), BlockscoutTransfers.Fees(transactions, address));
        var blocks = transactions.Select(static item => item.BlockNumber).OfType<long>().Concat(calls.Select(static item => item.BlockNumber)).Concat(tokens.Select(static item => item.BlockNumber));

        return new WalletRead(moves, balances, BlockCursor.Next(last, blocks));
    }

    /// <summary>
    /// The items of a list in a block from <paramref name="from"/> on; a pending one has no block and waits.
    /// </summary>
    private async Task<List<T>> List<T>(string address, BlockscoutList list, long? from, Func<T, ListedItem> describe, CancellationToken token)
    {
        var items = new List<T>();
        var listed = 0;
        var asked = new HashSet<string>(StringComparer.Ordinal);
        IReadOnlyDictionary<string, JsonElement>? next = null;

        for (var pages = 0; ; pages++)
        {
            if (pages >= MaxPages)
                throw new FormatException("The list pages on without end.");

            var page = await client.GetPage<T>(address, list, next, token);

            if (page.Items.Any(static item => item is null))
                throw new FormatException("A list holds an empty item.");

            var described = page.Items.Select(item => (Item: item, Listed: describe(item))).ToList();

            listed += described.Count;

            if (listed > MaxItems || !described.TrueForAll(static entry => IsValid(entry.Listed)))
                throw new FormatException("A list is beyond range or holds an item of another shape.");

            items.AddRange(described.Where(entry => entry.Listed.Block >= (from ?? 0)).Select(static entry => entry.Item));
            next = page.NextPageParams;

            if (next is null || described.Exists(entry => entry.Listed.Block < from))
                return items;

            if (!asked.Add(JsonSerializer.Serialize(next)))
                throw new FormatException("A list names the same page again.");
        }
    }

    private static bool IsValid(ListedItem item)
    {
        var hash = item.Hash.Length == 66
            && item.Hash.StartsWith("0x", StringComparison.Ordinal)
            && item.Hash.Skip(2).All(static character => char.IsAsciiDigit(character) || character is >= 'a' and <= 'f');
        var block = item.Block is null or (>= 0 and <= MaxBlock);
        var time = item.Timestamp is null || (item.Timestamp >= First && item.Timestamp < Last);

        return hash && block && time;
    }

    /// <summary>
    /// What a listed item is known by: its transaction, its block, none while pending, and its time.
    /// </summary>
    private sealed record ListedItem(string Hash, long? Block, DateTimeOffset? Timestamp);
}
