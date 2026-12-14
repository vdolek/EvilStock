using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// The moves of a transaction from the change of the address's balance. The change of the address that paid the fee
/// holds the fee; the rest comes in, known by the address, or goes out.
/// </summary>
public static class BalanceBooking
{
    public static List<ChainMove> Book(string transactionId, DateOnly day, string coin, string own, decimal change, decimal? fee)
    {
        var moves = new List<ChainMove>();
        var rest = change;

        if (fee is > 0)
        {
            moves.Add(new ChainMove(transactionId, day, coin, TransactionKind.Fee, -fee.Value, ""));
            rest += fee.Value;
        }

        if (rest > 0)
            moves.Add(new ChainMove(transactionId, day, coin, TransactionKind.TransferIn, rest, own));
        else if (rest < 0)
            moves.Add(new ChainMove(transactionId, day, coin, TransactionKind.TransferOut, rest, ""));

        return moves;
    }
}
