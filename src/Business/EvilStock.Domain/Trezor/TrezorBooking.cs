using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// The transactions of the Trezor Suite exports of one wallet, a portfolio for each coin. Every row carries the type of
/// its whole transaction: a received one brings its coins in; any other brings in what it sends to an address of its own
/// account and takes out what it sends elsewhere. The fee, on the first row, is the network's coin; a failed
/// transaction is only its fee.
/// </summary>
public static class TrezorBooking
{
    /// <summary>
    /// What identifies a part of a blockchain transaction: the coins it brings in, takes out, or pays as the fee.
    /// </summary>
    public static string DedupeKey(string transactionId, string coin, TransactionKind kind)
    {
        var part = string.Create(CultureInfo.InvariantCulture, $"{transactionId}/{coin}/{(int)kind}");

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(part)));
    }

    /// <summary>
    /// The transactions of the exports, each file one account; a transaction two files book alike is booked once. A
    /// coin or token no price source knows is skipped.
    /// </summary>
    public static TrezorBookingResult Book(IReadOnlyList<IReadOnlyList<TrezorRow>> files)
    {
        var transactions = new List<TrezorTransaction>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var skipped = new SortedSet<string>(StringComparer.Ordinal);

        void Add(TrezorRow row, string coin, TransactionKind kind, decimal quantity)
        {
            if (CryptoPrices.YahooSymbolOrDefault(coin) is null)
            {
                skipped.Add(coin);

                return;
            }

            var key = DedupeKey(row.TransactionId, coin, kind);

            if (keys.Add(key))
                transactions.Add(new TrezorTransaction(row, coin, kind, key, quantity));
        }

        foreach (var rows in files)
        {
            var own = rows
                .Where(static row => row.Type == TrezorRowType.Received)
                .Select(static row => row.Address)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var group in rows.GroupBy(static row => row.TransactionId, StringComparer.Ordinal))
            {
                var first = group.First();

                if (first.Type != TrezorRowType.Received && first.Fee > 0)
                    Add(first, first.FeeUnit, TransactionKind.Fee, -first.Fee);

                if (first.Type == TrezorRowType.Failed)
                    continue;

                var moves = group
                    .Where(static row => row.Amount > 0)
                    .GroupBy(row => new Move(row.AmountUnit, row.Type == TrezorRowType.Received || own.Contains(row.Address)));

                foreach (var move in moves)
                {
                    var quantity = move.Sum(static row => row.Amount);

                    Add(move.First(), move.Key.Coin, move.Key.In ? TransactionKind.TransferIn : TransactionKind.TransferOut, move.Key.In ? quantity : -quantity);
                }
            }
        }

        return new TrezorBookingResult(transactions, [.. skipped]);
    }

    private readonly record struct Move(string Coin, bool In);
}
