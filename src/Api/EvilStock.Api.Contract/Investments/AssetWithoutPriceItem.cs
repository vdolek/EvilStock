namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// An asset a portfolio held in the range with no price to value it; it counts zero.
/// </summary>
public sealed record AssetWithoutPriceItem
{
    public required string Symbol { get; init; }

    public required string Portfolio { get; init; }
}
