namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// <c>CreationDate</c> is in Unix seconds.
/// </summary>
public sealed record Trading212PieSettings(long Id, string Name, decimal? CreationDate = null);
