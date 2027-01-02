using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Api.Contract.Shares;

/// <summary>
/// Employee shares sold on a day; the proceeds less the fee leave the account.
/// </summary>
public sealed record ShareSaleCreate
{
    public required DateOnly Day { get; init; }

    /// <summary>
    /// May be a fraction, as a split leaves one.
    /// </summary>
    [Range(typeof(decimal), "0", ShareLimits.MaxShares, MinimumIsExclusive = true)]
    public required decimal Quantity { get; init; }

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
