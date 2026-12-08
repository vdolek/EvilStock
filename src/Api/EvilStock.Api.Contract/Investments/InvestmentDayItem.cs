namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// The selection at the end of a day, in CZK; deposits, withdrawals and the invested amount count from the first transaction.
/// </summary>
public sealed record InvestmentDayItem
{
    public required DateOnly Day { get; init; }

    public required decimal Value { get; init; }

    public required decimal Deposits { get; init; }

    public required decimal Withdrawals { get; init; }

    public required decimal Invested { get; init; }

    public required decimal Profit { get; init; }
}
