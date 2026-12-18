namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// How a year's employee share grants are taxed, in percent: the income tax rate, and the social and health insurance
/// rates with the share of the income they are levied on. A custom setting carries its one rate as the income tax rate.
/// </summary>
public sealed record ShareTaxSetting(
    ShareTaxMethod Method,
    decimal IncomeTaxRate,
    decimal SocialRate,
    decimal SocialBase,
    decimal HealthRate,
    decimal HealthBase,
    bool AboveSocialMaximum);
