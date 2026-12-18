namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// What a dividend paid before the tax withheld at source, in <c>Currency</c>.
/// </summary>
public sealed record PlannedGross(decimal Amount, string Currency);
