using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Api.Contract.Shares;

/// <summary>
/// Employee shares released on a day.
/// </summary>
public sealed record ShareVestingCreate
{
    public required DateOnly Day { get; init; }

    [Range(1, ShareLimits.MaxQuantity)]
    public required int Quantity { get; init; }
}
