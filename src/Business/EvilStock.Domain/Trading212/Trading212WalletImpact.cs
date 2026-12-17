namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// The cash the fill moved in the account's currency, fees included, and the fees charged on it.
/// </summary>
public sealed record Trading212WalletImpact(string Currency, decimal NetValue, IReadOnlyList<Trading212Tax>? Taxes = null);
