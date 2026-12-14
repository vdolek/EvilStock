using EvilBrains.EvilStock.Domain.Wallets;

namespace EvilBrains.EvilStock.Business.Wallets;

internal static class WalletNetworks
{
    /// <summary>
    /// The name the user knows the network by.
    /// </summary>
    public static string Name(WalletNetwork network)
    {
        return network switch
        {
            WalletNetwork.Bitcoin => "Bitcoin",
            WalletNetwork.Ethereum => "Ethereum",
            WalletNetwork.BnbSmartChain => "BNB Smart Chain",
            WalletNetwork.Solana => "Solana",
            WalletNetwork.Xrp => "XRP",
            _ => throw new ArgumentOutOfRangeException(nameof(network), network, message: null),
        };
    }
}
