using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The marginal rate of tax and insurance on employee share grants.
/// </summary>
public static class ShareTaxRate
{
    private const decimal Percent = 100;

    /// <summary>
    /// The components a method starts with.
    /// </summary>
    public static ShareTaxSetting Defaults(ShareTaxMethod method)
    {
        return method switch
        {
            ShareTaxMethod.Business => new ShareTaxSetting(method, 23, 29.2m, 55, 13.5m, 50, AboveSocialMaximum: false),
            ShareTaxMethod.Employment => new ShareTaxSetting(method, 23, 7.1m, 100, 4.5m, 100, AboveSocialMaximum: false),
            ShareTaxMethod.Custom => new ShareTaxSetting(method, 23, 0, 0, 0, 0, AboveSocialMaximum: false),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The marginal rate as a fraction: the income tax and each insurance on its base; no social insurance above its
    /// maximum base. A custom setting is its one rate.
    /// </summary>
    public static decimal Marginal(ShareTaxSetting setting)
    {
        if (setting.Method == ShareTaxMethod.Custom)
            return setting.IncomeTaxRate / Percent;

        var social = setting.AboveSocialMaximum ? 0 : setting.SocialRate * setting.SocialBase / Percent;
        var health = setting.HealthRate * setting.HealthBase / Percent;

        return (setting.IncomeTaxRate + social + health) / Percent;
    }
}
