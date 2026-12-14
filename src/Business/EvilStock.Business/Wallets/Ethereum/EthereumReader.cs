using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Ethereum;

namespace EvilBrains.EvilStock.Business.Wallets.Ethereum;

/// <summary>
/// Reads an Ethereum address from Blockscout: its transactions, the calls within them that pay it ether and the
/// transfers of the known tokens, from the newest block the last download read on.
/// </summary>
internal sealed class EthereumReader(IBlockscoutClient client) : IWalletReader
{
    // Far beyond any wallet; a source that pages on is broken.
    private const int MaxPages = 1_000;

    public WalletNetwork Network => WalletNetwork.Ethereum;

    public async Task<WalletRead> Read(string address, string? cursor, CancellationToken token)
    {
        var from = BlockCursor.FromOrDefault(cursor);
        var account = await client.GetAddress(address, token);
        var transactions = await this.List<BlockscoutTransaction>(address, BlockscoutList.Transactions, from, static item => item.BlockNumber, token);
        var calls = await this.List<BlockscoutInternalTransaction>(address, BlockscoutList.InternalTransactions, from, static item => item.BlockNumber, token);
        var tokens = await this.List<BlockscoutTokenTransfer>(address, BlockscoutList.TokenTransfers, from, static item => item.BlockNumber, token);
        var held = await client.ListTokenBalances(address, token);

        var balances = new List<CoinBalance> { new(BlockscoutTransfers.Coin, EvmBooking.Quantity(account.CoinBalance ?? "0", 18)) };

        foreach (var known in KnownTokens.TokensOf(WalletNetwork.Ethereum))
        {
            var units = held.Where(balance => string.Equals(balance.Token.AddressHash, known.Contract, StringComparison.OrdinalIgnoreCase)).Select(static balance => balance.Value).FirstOrDefault() ?? "0";

            balances.Add(new CoinBalance(known.Coin, EvmBooking.Quantity(units, known.Decimals)));
        }

        var moves = EvmBooking.Book(address, BlockscoutTransfers.Transfers(transactions, calls, tokens), BlockscoutTransfers.Fees(transactions, address));
        var blocks = transactions.Select(static item => item.BlockNumber).OfType<long>().Concat(calls.Select(static item => item.BlockNumber)).Concat(tokens.Select(static item => item.BlockNumber));

        return new WalletRead(moves, balances, BlockCursor.Next(from, blocks));
    }

    /// <summary>
    /// The items of a list in a block from <paramref name="from"/> on; a pending one has no block and waits.
    /// </summary>
    private async Task<List<T>> List<T>(string address, BlockscoutList list, long? from, Func<T, long?> block, CancellationToken token)
    {
        var items = new List<T>();
        IReadOnlyDictionary<string, JsonElement>? next = null;

        for (var pages = 0; ; pages++)
        {
            if (pages >= MaxPages)
                throw new FormatException("The list pages on without end.");

            var page = await client.GetPage<T>(address, list, next, token);

            if (page.Items.Any(static item => item is null))
                throw new FormatException("A list holds an empty item.");

            items.AddRange(page.Items.Where(item => block(item) is { } number && number >= (from ?? 0)));
            next = page.NextPageParams;

            if (next is null || page.Items.Any(item => block(item) < from))
                return items;
        }
    }
}
