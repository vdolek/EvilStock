using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Xrp;

namespace EvilBrains.EvilStock.Business.Wallets.Xrp;

/// <summary>
/// Reads an XRP Ledger account from a public server: its transactions in the validated ledgers from the newest one the
/// last download read on, each from the change of the account's balance.
/// </summary>
internal sealed class XrpReader(IXrplClient client) : IWalletReader
{
    // Far beyond any wallet; a source that lists more is broken.
    private const int MaxEntries = 10_000;

    private const int MaxPages = 1_000;

    private const string NotFound = "actNotFound";

    private const long MaxLedger = 10_000_000_000;

    private const int MaxMarkerLength = 200;

    public WalletNetwork Network => WalletNetwork.Xrp;

    public Task<string?> FindMissingSetting(CancellationToken token)
    {
        return Task.FromResult<string?>(null);
    }

    public async Task<WalletRead> Read(string address, string? cursor, CancellationToken token)
    {
        var from = BlockCursor.FromOrDefault(cursor);
        var entries = new List<XrplEntry>();
        var asked = new HashSet<string>(StringComparer.Ordinal);
        JsonElement? marker = null;

        for (var pages = 0; ; pages++)
        {
            if (pages >= MaxPages)
                throw new FormatException("The pages go on without end.");

            var page = await client.ListTransactions(address, from, marker, token);

            if (string.Equals(page.Error, NotFound, StringComparison.Ordinal))
                break;

            if (page is not { Error: null, Transactions: { } transactions } || !transactions.All(static entry => entry is not null && IsValid(entry.Tx)))
                throw new FormatException("A page is of another shape.");

            entries.AddRange(transactions);

            if (entries.Count > MaxEntries)
                throw new FormatException("The transactions are beyond range.");

            if (page.Marker is not { ValueKind: JsonValueKind.Object } next)
                break;

            if (next.GetRawText().Length > MaxMarkerLength || !asked.Add(next.GetRawText()))
                throw new FormatException("A page names an odd or the same page again.");

            marker = next;
        }

        var moves = entries.DistinctBy(static entry => entry.Tx.Hash, StringComparer.Ordinal).SelectMany(entry => XrpBooking.Book(address, entry)).ToList();
        var account = await client.GetAccount(address, token);
        var balance = account switch
        {
            { Error: NotFound } => 0m,
            { Error: null, AccountData: { } data } => XrpBooking.Quantity(data.Balance),
            _ => throw new FormatException("The account is of another shape."),
        };
        var ledgers = entries.Where(static entry => entry.Validated).Select(static entry => entry.Tx.LedgerIndex);

        return new WalletRead(moves, [new CoinBalance(XrpBooking.Coin, balance)], BlockCursor.Next(from, ledgers));
    }

    private static bool IsValid(XrplTransaction transaction)
    {
        return transaction.Hash.Length == 64
            && transaction.Hash.All(static character => char.IsAsciiDigit(character) || character is >= 'A' and <= 'F')
            && transaction.LedgerIndex is >= 0 and <= MaxLedger;
    }
}
