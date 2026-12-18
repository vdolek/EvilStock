namespace EvilBrains.EvilStock.Api.Contract.Incomes;

/// <summary>
/// The income of a calendar month in CZK, cut by the range, or a month of the forecast.
/// </summary>
public sealed record IncomeMonthItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    public required bool Forecast { get; init; }

    public required decimal Dividends { get; init; }

    public required decimal Interest { get; init; }

    public required decimal Staking { get; init; }

    /// <summary>
    /// None for a month of the forecast.
    /// </summary>
    public decimal? WithheldTax { get; init; }

    /// <summary>
    /// The income of the 12 whole months ending with this one divided by 12; none for a month of the forecast, a month
    /// not over at the end of the range, or one the selection did not exist 11 months before.
    /// </summary>
    public decimal? Average { get; init; }
}
