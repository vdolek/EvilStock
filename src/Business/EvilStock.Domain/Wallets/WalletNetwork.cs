namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// A blockchain a Trezor account reads its transactions from.
/// </summary>
public enum WalletNetwork
{
    Bitcoin = 1,

    Ethereum = 2,

    BnbSmartChain = 3,

    Solana = 4,

    Xrp = 5,
}
