using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// How a year's employee share grants are taxed, in percent; a custom setting carries its one rate as the income tax
/// rate.
/// </summary>
public sealed record ShareTaxYearSetting
{
    [EnumDataType(typeof(ShareTaxMethod))]
    public required ShareTaxMethod Method { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal IncomeTaxRate { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal SocialRate { get; init; }

    /// <summary>
    /// The share of the income social insurance is levied on.
    /// </summary>
    [Range(typeof(decimal), "0", "100")]
    public required decimal SocialBase { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal HealthRate { get; init; }

    /// <summary>
    /// The share of the income health insurance is levied on.
    /// </summary>
    [Range(typeof(decimal), "0", "100")]
    public required decimal HealthBase { get; init; }

    /// <summary>
    /// The income is above the maximum base of social insurance, so none is levied.
    /// </summary>
    public required bool AboveSocialMaximum { get; init; }
}
