namespace EvilBrains.EvilStock.Business.Wallets.Bitcoin;

/// <summary>
/// The number of confirmed transactions of an address and the newest of them.
/// </summary>
internal sealed record BitcoinAddressMark(int Count, string Newest);
