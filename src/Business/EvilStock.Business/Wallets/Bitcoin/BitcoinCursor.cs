namespace EvilBrains.EvilStock.Business.Wallets.Bitcoin;

/// <summary>
/// The number of confirmed transactions of each used address of the account that the last download booked.
/// </summary>
internal sealed record BitcoinCursor(Dictionary<string, int> Counts);
