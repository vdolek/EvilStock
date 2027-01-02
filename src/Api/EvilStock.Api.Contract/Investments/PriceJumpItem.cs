namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// A held asset whose price changed <see cref="Factor"/> times against the one before, up or down.
/// </summary>
public sealed record PriceJumpItem
{
    public required string Symbol { get; init; }

    public required string AssetKey { get; init; }

    public required decimal Factor { get; init; }
}
