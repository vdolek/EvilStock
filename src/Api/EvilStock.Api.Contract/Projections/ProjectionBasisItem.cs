namespace EvilBrains.EvilStock.Api.Contract.Projections;

/// <summary>
/// The whole months of history the projection comes from, from <c>From</c> to <c>To</c>; <c>ShortHistory</c> below twelve
/// of them. Returns as fractions, deposits in CZK. <c>AnnualReturn</c> is the history's, <c>PriorAnnualReturn</c> the
/// assumption of the selection's asset kinds, <c>HistoryWeight</c> the history's share against it and
/// <c>ExpectedAnnualReturn</c> the return the projection simulates. <c>AnnualVolatility</c> is the history's,
/// <c>PriorAnnualVolatility</c> the assumption the projection simulates from the prior alone.
/// </summary>
public sealed record ProjectionBasisItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    public required int Months { get; init; }

    public required bool ShortHistory { get; init; }

    public required double AnnualReturn { get; init; }

    public required double AnnualVolatility { get; init; }

    public required double PriorAnnualReturn { get; init; }

    public required double PriorAnnualVolatility { get; init; }

    public required double HistoryWeight { get; init; }

    public required double ExpectedAnnualReturn { get; init; }

    public required double AverageMonthlyDeposit { get; init; }

    public required double DepositTrendAnnual { get; init; }
}
