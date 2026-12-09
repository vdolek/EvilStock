using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// One portfolio of the selection at the last day, in CZK.
/// </summary>
public sealed record InvestmentPortfolioItem
{
    public required Guid PortfolioId { get; init; }

    public required string Name { get; init; }

    public required Platform Platform { get; init; }

    public required string Account { get; init; }

    public required decimal Value { get; init; }

    public required decimal Invested { get; init; }

    /// <summary>
    /// Since the portfolio's first transaction.
    /// </summary>
    public required decimal Profit { get; init; }

    /// <summary>
    /// Of the range, as a fraction.
    /// </summary>
    public required double TimeWeightedReturn { get; init; }

    /// <summary>
    /// Of the range, for a range longer than a year.
    /// </summary>
    public required double? TimeWeightedReturnAnnual { get; init; }

    /// <summary>
    /// The day of the last successful upload of the portfolio's account; none without one.
    /// </summary>
    public DateOnly? DataAsOf { get; init; }
}
