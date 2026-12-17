using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Api.Contract.Shares;

/// <summary>
/// Employee shares sold on a day; the proceeds less the fee leave the account.
/// </summary>
public sealed record ShareSaleCreate
{
    public required DateOnly Day { get; init; }

    [Range(1, ShareLimits.MaxQuantity)]
    public required int Quantity { get; init; }

    /// <summary>
    /// In the stock's currency.
    /// </summary>
    [Range(typeof(decimal), "0", ShareLimits.MaxAmount, MinimumIsExclusive = true)]
    public required decimal PricePerShare { get; init; }

    /// <summary>
    /// In the stock's currency, less than the proceeds.
    /// </summary>
    [Range(typeof(decimal), "0", ShareLimits.MaxAmount)]
    public required decimal Fee { get; init; }
}
