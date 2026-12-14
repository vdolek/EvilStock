using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

/// <summary>
/// The moves of a wallet's confirmed Bitcoin transactions. A transaction without an input of the wallet brings in what
/// it pays to the wallet's addresses, known by the least of them. One with an input of the wallet pays its fee and takes
/// out what its inputs of the wallet give beyond the fee and the change back to the wallet.
/// </summary>
public static class BitcoinBooking
{
    public const string Coin = "BTC";

    private const decimal SatoshisPerCoin = 100_000_000m;

    public static List<ChainMove> Book(IEnumerable<EsploraTransaction> transactions, IReadOnlySet<string> own)
    {
        var moves = new List<ChainMove>();

        foreach (var transaction in transactions.Where(static transaction => transaction.Status is { Confirmed: true, BlockTime: not null }).DistinctBy(static transaction => transaction.Txid, StringComparer.Ordinal))
        {
            var day = PragueCalendar.Day(DateTimeOffset.FromUnixTimeSeconds(transaction.Status.BlockTime!.Value));
            var spent = transaction.Vin
                .Select(static input => input.Prevout)
                .Where(output => output?.ScriptpubkeyAddress is { } address && own.Contains(address))
                .Sum(static output => output!.Value);
            var received = transaction.Vout.Where(output => output.ScriptpubkeyAddress is { } address && own.Contains(address)).ToList();
            var back = received.Sum(static output => output.Value);

            if (spent == 0)
            {
                if (back > 0)
                    moves.Add(new ChainMove(transaction.Txid, day, Coin, TransactionKind.TransferIn, back / SatoshisPerCoin, received.Select(static output => output.ScriptpubkeyAddress!).Min(StringComparer.Ordinal)!));

                continue;
            }

            if (transaction.Fee > 0)
                moves.Add(new ChainMove(transaction.Txid, day, Coin, TransactionKind.Fee, -transaction.Fee / SatoshisPerCoin, ""));

            var sent = spent - back - transaction.Fee;

            if (sent > 0)
                moves.Add(new ChainMove(transaction.Txid, day, Coin, TransactionKind.TransferOut, -sent / SatoshisPerCoin, ""));
        }

        return moves;
    }

    /// <summary>
    /// The confirmed balance of an address in coins.
    /// </summary>
    public static decimal Balance(EsploraStats stats)
    {
        return (stats.FundedTxoSum - stats.SpentTxoSum) / SatoshisPerCoin;
    }
}
