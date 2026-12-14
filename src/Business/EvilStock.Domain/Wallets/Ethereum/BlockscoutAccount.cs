namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

/// <summary>
/// The sender or the recipient of a transfer; none where a transaction creates a contract.
/// </summary>
public sealed record BlockscoutAccount(string Hash);
