using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.NodeReal;

namespace EvilBrains.EvilStock.Business.Wallets.NodeReal;

/// <summary>
/// Reads an address of a network from NodeReal: the transactions, calls and known token transfers it sent and those it
/// received, from a day before the newest block the last download read on. Each direction lists the transactions and
/// calls apart from the token transfers of the known contracts. A transfer of the address to itself is listed in both
/// directions and read once. The gas of a transaction it sent is what the transaction's receipt states.
/// </summary>
internal sealed class NodeRealReader(NodeRealChain chain, INodeRealClient client, ISourceKeyStore keys) : IWalletReader
{
    // Far beyond any wallet; a source that pages on is broken.
    private const int MaxPages = 1_000;

    private const int MaxItems = 10_000;

    private const long MaxBlock = 10_000_000_000;

    private const int MaxPageKeyLength = 200;

    private static readonly DateTimeOffset Last = new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public WalletNetwork Network => chain.Network;

    public async Task<string?> FindMissingSetting(CancellationToken token)
    {
        return await keys.FindSourceSecret(KeySource.NodeReal, token) is null ? "klíč NodeReal" : null;
    }

    public async Task<WalletRead> Read(string address, string? cursor, CancellationToken token)
    {
        var last = BlockCursor.FromOrDefault(cursor);
        var from = this.FirstBlock(last);
        var contracts = KnownTokens.TokensOf(chain.Network)
            .Select(static known => known.Contract)
            .ToList();
        var lists = new List<TransferList>();

        foreach (var direction in (NodeRealDirection[])[NodeRealDirection.From, NodeRealDirection.To])
        {
            lists.Add(await this.List(address, direction, contracts: null, from, token));

            if (contracts.Count > 0)
                lists.Add(await this.List(address, direction, contracts, from, token));
        }

        var transfers = lists
            .SelectMany(static list => list.Transfers)
            .Distinct()
            .ToList();

        var balances = new List<CoinBalance> { new(NodeRealTransfers.Coin(chain.Network), EvmBooking.HexQuantity(await client.GetBalance(chain, address, token), NodeRealTransfers.Decimals)) };

        foreach (var known in KnownTokens.TokensOf(chain.Network))
            balances.Add(new CoinBalance(known.Coin, EvmBooking.HexQuantity(await client.GetTokenBalance(chain, known.Contract, address, token), known.Decimals)));

        var receipts = new Dictionary<string, NodeRealReceipt>(StringComparer.Ordinal);

        foreach (var hash in NodeRealTransfers.Sent(transfers, address).Select(static transfer => transfer.Hash).Distinct())
            receipts[hash] = await client.GetReceipt(chain, hash, token);

        var moves = EvmBooking.Book(address, NodeRealTransfers.Transfers(chain.Network, transfers), NodeRealTransfers.Fees(chain.Network, transfers, address, receipts));

        return new WalletRead(moves, balances, BlockCursor.Next(last, lists.Select(static list => list.Newest)));
    }

    /// <summary>
    /// The block a download reads from: a day before the newest block the last one read, or none to read the whole
    /// history of an address read first.
    /// </summary>
    private long? FirstBlock(long? last)
    {
        return last is { } block ? Math.Max(0, block - chain.Window) : null;
    }

    private static long Block(NodeRealTransfer transfer)
    {
        var digits = transfer.BlockNum.StartsWith("0x", StringComparison.Ordinal) ? transfer.BlockNum[2..] : "";

        if (digits.Length is 0 or > 16
            || !long.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var block)
            || block is < 0 or > MaxBlock)
        {
            throw new FormatException("A block is of another shape or beyond range.");
        }

        return block;
    }

    private bool IsValid(NodeRealTransfer transfer)
    {
        var hash = transfer.Hash.Length == 66
            && transfer.Hash.StartsWith("0x", StringComparison.Ordinal)
            && transfer.Hash[2..].All(static character => char.IsAsciiDigit(character) || character is >= 'a' and <= 'f');
        var time = transfer.BlockTimeStamp >= chain.First.ToUnixTimeSeconds() && transfer.BlockTimeStamp < Last.ToUnixTimeSeconds();
        var category = transfer.Category is NodeRealTransfers.External or NodeRealTransfers.Internal or NodeRealTransfers.Token;
        var indexed = transfer.LogIndex is not null && transfer.TraceIndex is not null;

        return hash && time && category && indexed;
    }

    /// <summary>
    /// The booked transfers of a list in a block from <paramref name="from"/> on, and the newest block it lists.
    /// </summary>
    private async Task<TransferList> List(string address, NodeRealDirection direction, IReadOnlyList<string>? contracts, long? from, CancellationToken token)
    {
        var transfers = new List<NodeRealTransfer>();
        long newest = 0;
        var listed = 0;
        var asked = new HashSet<string>(StringComparer.Ordinal);
        string? pageKey = null;

        for (var pages = 0; ; pages++)
        {
            if (pages >= MaxPages)
                throw new FormatException("The list pages on without end.");

            var page = await client.ListTransfers(chain, address, direction, contracts, pageKey, token);

            if (page.Transfers.Count > NodeRealPage.MaxCount)
                throw new FormatException("A page holds more transfers than asked.");

            if (page.Transfers.Any(static transfer => transfer is null))
                throw new FormatException("A list holds an empty transfer.");

            if (!page.Transfers.All(this.IsValid))
                throw new FormatException("A list holds a transfer of another shape.");

            listed += page.Transfers.Count;

            if (listed > MaxItems)
                throw new FormatException("A list is beyond range.");

            var blocks = page.Transfers
                .Select(static transfer => (Transfer: transfer, Block: Block(transfer)))
                .ToList();

            newest = blocks
                .Select(static entry => entry.Block)
                .Append(newest)
                .Max();

            // The source is untrusted: a token of another contract is not kept.
            transfers.AddRange(blocks
                .Where(entry => entry.Block >= (from ?? 0) && NodeRealTransfers.IsKept(chain.Network, entry.Transfer))
                .Select(static entry => entry.Transfer));

            if (string.IsNullOrEmpty(page.PageKey) || blocks.Exists(entry => entry.Block < from))
                return new TransferList(transfers, newest);

            if (page.PageKey.Length > MaxPageKeyLength || !asked.Add(page.PageKey))
                throw new FormatException("A list names an odd or the same page again.");

            pageKey = page.PageKey;
        }
    }

    private sealed record TransferList(List<NodeRealTransfer> Transfers, long Newest);
}
