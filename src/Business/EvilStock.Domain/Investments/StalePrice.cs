namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// An asset and the day of its newest price.
/// </summary>
public sealed record StalePrice(Guid AssetId, DateOnly Day);
