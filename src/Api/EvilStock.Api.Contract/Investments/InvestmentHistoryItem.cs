namespace EvilBrains.EvilStock.Api.Contract.Investments;

public sealed record InvestmentHistoryItem
{
    public required IReadOnlyList<InvestmentDayItem> Days { get; init; }

    public required InvestmentPeriodItem Period { get; init; }

    /// <summary>
    /// Symbols of what the selection held in the range with no price to value it; it counts zero.
    /// </summary>
    public required IReadOnlyList<string> AssetsWithoutPrice { get; init; }

    /// <summary>
    /// Transfers of the selection counted as a deposit or a withdrawal for want of their other side.
    /// </summary>
    public required int UnpairedTransfers { get; init; }
}
