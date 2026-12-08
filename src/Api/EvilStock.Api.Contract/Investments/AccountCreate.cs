using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Investments;

public sealed record AccountCreate
{
    [EnumDataType(typeof(Platform))]
    public required Platform Platform { get; init; }

    [Required(AllowEmptyStrings = true)]
    [StringLength(InvestmentName.MaxLength)]
    public required string Name { get; init; }
}
