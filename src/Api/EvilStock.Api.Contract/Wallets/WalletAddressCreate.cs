using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Wallets;

namespace EvilBrains.EvilStock.Api.Contract.Wallets;

/// <summary>
/// An address of the network; on Bitcoin the zpub of a native SegWit account.
/// </summary>
public sealed record WalletAddressCreate
{
    [EnumDataType(typeof(WalletNetwork))]
    public required WalletNetwork Network { get; init; }

    [Required(AllowEmptyStrings = true)]
    [StringLength(WalletAddressLimits.InputMaxLength)]
    public required string Address { get; init; }
}
