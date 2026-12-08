namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// The indicators of the range, amounts in CZK, returns as fractions. An annual return exists only for a range longer
/// than a year, a money-weighted one only where a rate solves the flows.
/// </summary>
public sealed record InvestmentPeriodItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    public required decimal Deposits { get; init; }

    public required decimal Withdrawals { get; init; }

    public required decimal Profit { get; init; }

    public required double TimeWeightedReturn { get; init; }

    public required double? TimeWeightedReturnAnnual { get; init; }

    public required double? MoneyWeightedReturn { get; init; }

    public required double? MoneyWeightedReturnAnnual { get; init; }
}
