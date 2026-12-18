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

    /// <summary>
    /// A grant of the year has no price or no ČNB rate on its day, so the income and the tax leave it out.
    /// </summary>
    public required bool Incomplete { get; init; }

    public decimal? Tax { get; init; }
}
