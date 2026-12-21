namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// A Bitcoin account key is stored encrypted and bound to its row; the address column holds its fingerprint.
/// </summary>
internal static class BitcoinKeys
{
    public static string Associated(Guid addressId)
    {
        return "wallet-address:" + addressId.ToString("N", CultureInfo.InvariantCulture);
    }
}
