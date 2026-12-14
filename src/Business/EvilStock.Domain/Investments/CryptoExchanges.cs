namespace EvilBrains.EvilStock.Domain.Investments;

public static class CryptoExchanges
{
    /// <summary>
    /// Whether the user may pair a transfer out of one coin with a transfer in of another as an exchange: both of one
    /// account, the transfer in on the same day or the next.
    /// </summary>
    public static bool Fits(CryptoTransfer given, CryptoTransfer received)
    {
        return given.Kind == TransactionKind.TransferOut
            && received.Kind == TransactionKind.TransferIn
            && given.AccountId == received.AccountId
            && given.AssetId != received.AssetId
            && received.Day >= given.Day
            && received.Day <= given.Day.AddDays(1);
    }
}
