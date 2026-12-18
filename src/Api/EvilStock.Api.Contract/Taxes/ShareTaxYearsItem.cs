namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The years of an employee shares account, newest first, and the setting each method starts with.
/// </summary>
public sealed record ShareTaxYearsItem
{
    public required IReadOnlyList<ShareTaxYearItem> Years { get; init; }

    public required IReadOnlyList<ShareTaxYearSetting> Defaults { get; init; }
}
