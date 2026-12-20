using EvilBrains.EvilStock.Domain.Wallets;

namespace EvilBrains.EvilStock.Business.Wallets.NodeReal;

/// <summary>
/// A network NodeReal reads: its node, about a day of its blocks and the first day it ran.
/// </summary>
internal sealed record NodeRealChain(WalletNetwork Network, Uri Node, long Window, DateTimeOffset First)
{
    public static readonly NodeRealChain Ethereum = new(WalletNetwork.Ethereum, WalletHosts.NodeRealEthereum, 7_200, new DateTimeOffset(2015, 7, 30, 0, 0, 0, TimeSpan.Zero));

    public static readonly NodeRealChain BnbSmartChain = new(WalletNetwork.BnbSmartChain, WalletHosts.NodeRealBnbSmartChain, 200_000, new DateTimeOffset(2020, 8, 29, 0, 0, 0, TimeSpan.Zero));
}
