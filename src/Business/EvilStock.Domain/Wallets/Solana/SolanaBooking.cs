using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Wallets.Solana;

/// <summary>
/// The moves of a Solana transaction from the change of the address's balance; a failed one changes only the fee.
/// </summary>
public static class SolanaBooking
{
    public const string Coin = "SOL";

    private const decimal LamportsPerSol = 1_000_000_000m;

    // 2100-01-01.
    private const long MaxTime = 4_102_444_800;

    /// <summary>
    /// The moves of the address in the transaction, none where it is not among its accounts; a
    /// <see cref="FormatException"/> for one of another shape.
    /// </summary>
    public static List<ChainMove> Book(string own, SolanaSignature signature, SolanaTransaction transaction)
    {
        var keys = transaction.Transaction.Message.AccountKeys;
        var meta = transaction.Meta;
        var index = keys.ToList().FindIndex(key => string.Equals(key.Pubkey, own, StringComparison.Ordinal));

        if (index < 0)
            return [];

        var time = transaction.BlockTime ?? signature.BlockTime;

        if (meta.PreBalances.Count != keys.Count
            || meta.PostBalances.Count != keys.Count
            || meta.Fee < 0
            || time is not (> 0 and < MaxTime)
            || meta.PreBalances[index] < 0
            || meta.PostBalances[index] < 0)
        {
            throw new FormatException("A transaction is of another shape.");
        }

        var day = PragueCalendar.Day(DateTimeOffset.FromUnixTimeSeconds(time.Value));
        var change = (meta.PostBalances[index] - meta.PreBalances[index]) / LamportsPerSol;

        return BalanceBooking.Book(signature.Signature, day, Coin, own, change, index == 0 ? meta.Fee / LamportsPerSol : null);
    }

    public static decimal Quantity(long lamports)
    {
        return lamports / LamportsPerSol;
    }
}
