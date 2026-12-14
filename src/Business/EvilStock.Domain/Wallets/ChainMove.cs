using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;

namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// What a confirmed blockchain transaction brings to the portfolio of a coin: <c>Quantity</c> of it, negative where it
/// leaves. <c>Address</c> is the own address of a transfer in and empty otherwise, as in the export.
/// </summary>
public sealed record ChainMove(string TransactionId, DateOnly Day, string Coin, TransactionKind Kind, decimal Quantity, string Address)
{
    /// <summary>
    /// The key of the same part of the transaction booked from a Trezor Suite export.
    /// </summary>
    public string DedupeKey => TrezorBooking.DedupeKey(this.TransactionId, this.Coin, this.Kind, this.Address);
}
