using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Incomes;

public sealed record IncomePortfolioItem
{
    public required Guid PortfolioId { get; init; }

    public required string Name { get; init; }

    public required Platform Platform { get; init; }

    public required string Account { get; init; }
}
