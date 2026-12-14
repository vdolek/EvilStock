using EvilBrains.EvilStock.Domain.Wallets;

namespace EvilBrains.EvilStock.Api.Contract.Wallets;

/// <summary>
/// A public address of a Trezor account in its network's canonical form; on Bitcoin the account's public key.
/// </summary>
public sealed record WalletAddressItem
{
    public required Guid Id { get; init; }

    public required WalletNetwork Network { get; init; }

    public required string Address { get; init; }
}
