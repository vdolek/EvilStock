namespace EvilBrains.EvilStock.Domain.Shares;

/// <summary>
/// What the splits add to the shares, and the days of the splits left out.
/// </summary>
public sealed record BookableSplits(IReadOnlyList<ShareChange> Changes, IReadOnlyList<DateOnly> LeftOut);
