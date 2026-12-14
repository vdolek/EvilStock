namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

/// <summary>
/// What the address holds of a token, in the token's smallest unit.
/// </summary>
public sealed record BlockscoutTokenBalance(BlockscoutToken Token, string Value);
