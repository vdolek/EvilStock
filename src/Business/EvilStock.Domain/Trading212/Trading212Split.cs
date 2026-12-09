namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// From <c>Day</c> on, one piece of the instrument is <c>Ratio</c> pieces.
/// </summary>
public sealed record Trading212Split(string Ticker, DateOnly Day, decimal Ratio);
