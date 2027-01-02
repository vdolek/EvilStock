namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// An asset whose close of <see cref="Day"/> is <see cref="Factor"/> times the one before it, or that many times less.
/// </summary>
public sealed record PriceJump(Guid AssetId, DateOnly Day, decimal Factor);
