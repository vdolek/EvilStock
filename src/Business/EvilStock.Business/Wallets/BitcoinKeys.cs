using System.Security.Cryptography;
using System.Text;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// A Bitcoin account key is stored encrypted, bound to its row; the address column holds its SHA-256, which finds a
/// duplicate.
/// </summary>
internal static class BitcoinKeys
{
    public const string Unreadable = "Klíč nejde bez šifrovacího klíče nasazení přečíst";

    public static string Associated(Guid addressId)
    {
        return "wallet-address:" + addressId.ToString("N", CultureInfo.InvariantCulture);
    }

    public static string Fingerprint(string key)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }
}
