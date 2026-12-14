namespace EvilBrains.EvilStock.Domain.Shares;

/// <summary>
/// The change of the shares held by one entry.
/// </summary>
public sealed record ShareChange(DateOnly Day, decimal Quantity);
