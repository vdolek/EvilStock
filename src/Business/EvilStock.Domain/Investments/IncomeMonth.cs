namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The income of a calendar month in CZK, cut by the range, or a month of the forecast. <c>Average</c> is the income of
/// the 12 whole months ending with it divided by 12; none for a month of the forecast, a month not over at the end of the
/// range, or a month the selection did not exist 11 months before.
/// </summary>
public sealed record IncomeMonth(
    DateOnly From,
    DateOnly To,
    bool Forecast,
    decimal Dividends,
    decimal Interest,
    decimal Staking,
    decimal? WithheldTax,
    decimal? Average);
