namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// All portfolios of one tag together at the last day, in CZK; the portfolios without a tag have no tag id and name.
/// </summary>
public sealed record InvestmentTagItem
{
    public Guid? TagId { get; init; }

    public string? Name { get; init; }

    public required decimal Value { get; init; }

    public required decimal Invested { get; init; }

    /// <summary>
    /// Since the first transaction of the tag's portfolios.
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
    /// The oldest data day of the tag's portfolios; none when none has one.
    /// </summary>
    public DateOnly? DataAsOf { get; init; }
}
