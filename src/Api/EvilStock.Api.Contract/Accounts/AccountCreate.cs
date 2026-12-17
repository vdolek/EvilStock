using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Stocks;

namespace EvilBrains.EvilStock.Api.Contract.Accounts;

public sealed record AccountCreate
{
    [EnumDataType(typeof(Platform))]
    public required Platform Platform { get; init; }

    [Required(AllowEmptyStrings = true)]
    [StringLength(InvestmentName.MaxLength)]
    public required string Name { get; init; }

    /// <summary>
    /// The Yahoo Finance symbol of the stock; required of an employee shares account and refused of any other.
    /// </summary>
    [StringLength(StockSymbol.MaxLength)]
    public string? ShareSymbol { get; init; }
}
