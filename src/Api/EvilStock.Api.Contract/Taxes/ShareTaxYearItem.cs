namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// A year with grants or with its taxation set: the setting and its marginal rate as a fraction where set, the income
/// from the year's grants in CZK at the daily ČNB rate, and the tax and insurance on it where set.
/// </summary>
public sealed record ShareTaxYearItem
{
    public required int Year { get; init; }

    public ShareTaxYearSetting? Setting { get; init; }

    public decimal? Marginal { get; init; }

    public required decimal Income { get; init; }

    public decimal? Tax { get; init; }
}
