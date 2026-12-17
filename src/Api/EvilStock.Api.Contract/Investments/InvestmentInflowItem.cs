namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// A deposit, or a transfer from a portfolio outside the selection, at its value of the day in CZK. The source exists
/// only for a transfer paired with its other side.
/// </summary>
public sealed record InvestmentInflowItem
{
    public required DateOnly Day { get; init; }

    public required string Portfolio { get; init; }

    public required string Account { get; init; }

    public Guid? SourcePortfolioId { get; init; }

    public string? SourcePortfolio { get; init; }

    public string? SourceAccount { get; init; }

    public required decimal Amount { get; init; }
}
