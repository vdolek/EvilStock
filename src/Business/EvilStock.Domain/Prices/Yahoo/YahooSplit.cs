namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

/// <summary>
/// A split gives <c>Numerator</c> pieces for <c>Denominator</c>.
/// </summary>
public sealed record YahooSplit(long Date, decimal Numerator, decimal Denominator);
