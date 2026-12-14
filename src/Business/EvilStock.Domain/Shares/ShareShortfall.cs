namespace EvilBrains.EvilStock.Domain.Shares;

/// <summary>
/// The first day that ends with fewer than no shares, and the shares held at its end.
/// </summary>
public sealed record ShareShortfall(DateOnly Day, decimal Held);
