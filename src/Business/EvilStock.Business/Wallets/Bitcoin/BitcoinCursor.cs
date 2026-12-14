namespace EvilBrains.EvilStock.Business.Wallets.Bitcoin;

/// <summary>
/// What the last download booked of each used address of the account, keyed by its chain and index, such as
/// <c>1/4</c> for the fifth change address.
/// </summary>
internal sealed record BitcoinCursor(Dictionary<string, BitcoinAddressMark>? Addresses);
