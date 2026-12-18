namespace EvilBrains.EvilStock.Api.Contract.Projections;

/// <summary>
/// The whole months of history the projection comes from, from <c>From</c> to <c>To</c>; <c>ShortHistory</c> below twelve
/// of them. Returns as fractions, deposits in CZK.
/// </summary>
public sealed record ProjectionBasisItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    public required int Months { get; init; }

    public required bool ShortHistory { get; init; }

    public required double AnnualReturn { get; init; }

    public required double AnnualVolatility { get; init; }

    public required double AverageMonthlyDeposit { get; init; }

    public required double DepositTrendAnnual { get; init; }
}
