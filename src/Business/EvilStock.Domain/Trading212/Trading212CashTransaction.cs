namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// A move of the account's cash; <c>Amount</c> is signed.
/// </summary>
public sealed record Trading212CashTransaction(string Reference, string Type, decimal Amount, string Currency, DateTimeOffset DateTime);
