namespace EvilBrains.EvilStock.Api.Contract.Trading212;

public sealed record Trading212HeldTitleItem
{
    public required Guid AssetId { get; init; }

    public required string Symbol { get; init; }

    public required decimal Quantity { get; init; }
}
