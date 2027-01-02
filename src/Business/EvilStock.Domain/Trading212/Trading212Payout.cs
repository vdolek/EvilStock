namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// The cash a dividend paid and its gross amount, none where unknown; a correction of the withheld tax is a dividend
/// with a gross amount of zero. A return of capital is no payout here.
/// </summary>
public sealed record Trading212Payout(DateOnly Day, decimal Net, string Currency, decimal? Gross, string? GrossCurrency);
