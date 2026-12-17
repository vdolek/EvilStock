namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// A fee charged on a fill, negative; the currency conversion fee is one.
/// </summary>
public sealed record Trading212Tax(string Name, string Currency, decimal Quantity);
