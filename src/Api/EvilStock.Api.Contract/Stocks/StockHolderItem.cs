using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Stocks;

public sealed record StockHolderItem
{
    public required Platform Platform { get; init; }

    public required string Account { get; init; }

    public required string Portfolio { get; init; }
}
