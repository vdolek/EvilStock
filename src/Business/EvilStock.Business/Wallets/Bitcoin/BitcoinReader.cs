using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

namespace EvilBrains.EvilStock.Business.Wallets.Bitcoin;

/// <summary>
/// Reads a native SegWit account from its zpub: the receiving and the change addresses until 20 unused ones in a row.
/// An address whose count or newest transaction differs from the last download is read whole; the dedupe keys keep
/// what was booked. Only the derived addresses leave the application.
/// </summary>
internal sealed class BitcoinReader(IEsploraClient client) : IWalletReader
{
    private const int Gap = 20;

    private const int PageSize = 25;

    // Far beyond any wallet; a source that reports more is broken.
    private const uint MaxIndex = 10_000;

    private const int MaxTransactions = 10_000;

    // 2100-01-01; a block time beyond it is no answer of a working source.
    private const long MaxBlockTime = 4_102_444_800;

    public WalletNetwork Network => WalletNetwork.Bitcoin;

    public Task<string?> FindMissingSetting(CancellationToken token)
    {
        return Task.FromResult<string?>(null);
    }

    public async Task<WalletRead> Read(string address, string? cursor, CancellationToken token)
    {
        var account = WalletAddressFormat.BitcoinAccountKey(address);
        var marks = Marks(cursor);
        var used = new List<UsedAddress>();

        foreach (var change in (bool[])[false, true])
        {
            var unused = 0;

            for (var index = 0u; unused < Gap; index++)
            {
                if (index >= MaxIndex)
                    throw new FormatException("The account uses more addresses than any wallet.");

                var derived = WalletAddressFormat.BitcoinAddress(account, change, index);
                var stats = Checked((await client.GetAddress(derived, token))?.ChainStats);

                if (stats.TxCount == 0)
                {
                    unused++;

                    continue;
                }

                unused = 0;
                used.Add(new UsedAddress(string.Create(CultureInfo.InvariantCulture, $"{(change ? 1 : 0)}/{index}"), derived, stats));
            }
        }

        var transactions = new List<EsploraTransaction>();
        var booked = new Dictionary<string, BitcoinAddressMark>(StringComparer.Ordinal);

        foreach (var own in used)
        {
            var newest = await this.ListPage(own.Address, afterTxid: null, token);

            if (newest.Count == 0)
                throw new FormatException("A used address lists no transaction.");

            var mark = new BitcoinAddressMark(own.Stats.TxCount, newest[0].Txid);

            if (mark != marks.GetValueOrDefault(own.Key))
                transactions.AddRange(await this.ListAll(own, newest, token));

            booked[own.Key] = mark;
        }

        return new WalletRead(
            BitcoinBooking.Book(transactions, used.Select(static own => own.Address).ToHashSet(StringComparer.Ordinal)),
            [new CoinBalance(BitcoinBooking.Coin, used.Sum(static own => BitcoinBooking.Balance(own.Stats)))],
            JsonSerializer.Serialize(new BitcoinCursor(booked)));
    }

    private static Dictionary<string, BitcoinAddressMark> Marks(string? cursor)
    {
        if (cursor is null)
            return [];

        try
        {
            return JsonSerializer.Deserialize<BitcoinCursor>(cursor)?.Addresses ?? [];
        }
        catch (JsonException)
        {
            // A cursor of another shape reads the account whole.
            return [];
        }
    }

    private static EsploraStats Checked(EsploraStats? stats)
    {
        return stats is { TxCount: >= 0, FundedTxoSum: >= 0, SpentTxoSum: >= 0 } && stats.SpentTxoSum <= stats.FundedTxoSum
            ? stats
            : throw new FormatException("The address reports no counts or negative ones.");
    }

    private static bool IsValid(EsploraTransaction? transaction)
    {
        return transaction is { Fee: >= 0, Vin: not null, Vout: not null, Status: not null }
            && transaction.Txid is { Length: 64 } txid
            && txid.All(char.IsAsciiHexDigitLower)
            && transaction.Status.BlockTime is null or (>= 0 and < MaxBlockTime)
            && transaction.Vin.All(static input => input is { Prevout: null or { Value: >= 0 } })
            && transaction.Vout.All(static output => output is { Value: >= 0 });
    }

    /// <summary>
    /// Every transaction of the address, from its newest page on.
    /// </summary>
    private async Task<List<EsploraTransaction>> ListAll(UsedAddress own, List<EsploraTransaction> newest, CancellationToken token)
    {
        var transactions = new List<EsploraTransaction>(newest);
        var seen = newest.Select(static transaction => transaction.Txid).ToHashSet(StringComparer.Ordinal);
        var page = newest;

        while (page.Count >= PageSize)
        {
            page = await this.ListPage(own.Address, transactions[^1].Txid, token);

            if (page.Exists(transaction => !seen.Add(transaction.Txid)) || seen.Count > MaxTransactions)
                throw new FormatException("The pages repeat a transaction or run on without end.");

            transactions.AddRange(page);
        }

        if (transactions.Count < own.Stats.TxCount)
            throw new FormatException("The address lists fewer transactions than it counts.");

        return transactions;
    }

    private async Task<List<EsploraTransaction>> ListPage(string address, string? afterTxid, CancellationToken token)
    {
        var page = await client.ListTransactions(address, afterTxid, token);

        return page.TrueForAll(IsValid) ? page : throw new FormatException("A transaction is empty or out of range.");
    }

    private sealed record UsedAddress(string Key, string Address, EsploraStats Stats);
}
