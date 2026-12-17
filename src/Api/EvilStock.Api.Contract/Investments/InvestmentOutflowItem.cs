namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// A withdrawal, or a transfer to a portfolio outside the selection, at its value of the day in CZK. The target exists
/// only for a transfer paired with its other side.
/// </summary>
public sealed record InvestmentOutflowItem
{
    public required DateOnly Day { get; init; }

    public required Guid PortfolioId { get; init; }

    public required string Portfolio { get; init; }

    public required string Account { get; init; }

    public Guid? TargetPortfolioId { get; init; }

    public string? TargetPortfolio { get; init; }

    public string? TargetAccount { get; init; }

    public required decimal Amount { get; init; }
}
