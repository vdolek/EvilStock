namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// The cash the fill moved in the account's currency, fees included.
/// </summary>
public sealed record Trading212WalletImpact(string Currency, decimal NetValue);
