using System.Text.Json;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Wallets.Xrp;

/// <summary>
/// The moves of an XRP Ledger transaction from the change of the address's account entry; a validated one only.
/// </summary>
public static class XrpBooking
{
    public const string Coin = "XRP";

    private const decimal DropsPerXrp = 1_000_000m;

    // All the XRP there is.
    private const long MaxDrops = 100_000_000_000_000_000;

    private const string AccountRoot = "AccountRoot";

    private static readonly DateTimeOffset Epoch = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    // 2100-01-01.
    private const long MaxDate = 3_155_760_000;

    /// <summary>
    /// The moves of the address in the transaction; a <see cref="FormatException"/> for one of another shape.
    /// </summary>
    public static List<ChainMove> Book(string own, XrplEntry entry)
    {
        if (!entry.Validated)
            return [];

        if (entry.Tx.Date is < 0 or > MaxDate)
            throw new FormatException("A transaction is of another shape.");

        var change = 0L;

        foreach (var affected in entry.Meta.AffectedNodes)
        {
            if (affected.CreatedNode is { LedgerEntryType: AccountRoot, NewFields: { } created } && Is(created, own))
                change = checked(change + Drops(created.Balance));

            foreach (var node in (XrplNode?[])[affected.ModifiedNode, affected.DeletedNode])
            {
                if (node is { LedgerEntryType: AccountRoot, FinalFields: { } final } && Is(final, own) && node.PreviousFields?.Balance is { } previous)
                    change = checked(change + Drops(final.Balance) - Drops(previous));
            }
        }

        var day = PragueCalendar.Day(Epoch.AddSeconds(entry.Tx.Date));
        var fee = string.Equals(entry.Tx.Account, own, StringComparison.Ordinal) ? Drops(entry.Tx.Fee) / DropsPerXrp : (decimal?)null;

        return BalanceBooking.Book(entry.Tx.Hash, day, Coin, own, change / DropsPerXrp, fee);
    }

    /// <summary>
    /// A balance of drops as a quantity of XRP; a <see cref="FormatException"/> for one out of range.
    /// </summary>
    public static decimal Quantity(string drops)
    {
        return Drops(drops) / DropsPerXrp;
    }

    private static bool Is(XrplFields fields, string own)
    {
        return string.Equals(fields.Account, own, StringComparison.Ordinal);
    }

    private static long Drops(JsonElement? balance)
    {
        return balance is { ValueKind: JsonValueKind.String } text ? Drops(text.GetString()!) : throw new FormatException("A balance is not of drops.");
    }

    private static long Drops(string drops)
    {
        if (!long.TryParse(drops, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value > MaxDrops)
            throw new FormatException("An amount of drops is beyond range.");

        return value;
    }
}
