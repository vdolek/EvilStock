namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// One payout of one instrument in the account's currency.
/// </summary>
public sealed record Trading212Dividend(string Reference, decimal Amount, string Currency, DateTimeOffset PaidOn, string Type, Trading212Instrument Instrument);
