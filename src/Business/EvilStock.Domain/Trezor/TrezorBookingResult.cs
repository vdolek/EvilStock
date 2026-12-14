namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// The transactions of the exports and the symbols of the tokens no price source knows, which are not booked.
/// </summary>
public sealed record TrezorBookingResult(IReadOnlyList<TrezorTransaction> Transactions, IReadOnlyList<string> SkippedTokens);
