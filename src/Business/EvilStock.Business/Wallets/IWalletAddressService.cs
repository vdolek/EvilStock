using EvilBrains.EvilStock.Api.Contract.Wallets;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// The public addresses a Trezor account reads its transactions from.
/// </summary>
public interface IWalletAddressService
{
    /// <summary>
    /// By network, then by address.
    /// </summary>
    public Task<WalletAddressesResult> ListWalletAddresses(Guid accountId, CancellationToken token);

    /// <summary>
    /// Stores the address in its network's canonical form.
    /// </summary>
    public Task<WalletAddressResult> AddWalletAddress(Guid accountId, WalletAddressCreate request, CancellationToken token);

    /// <summary>
    /// Deletes the address and keeps its transactions; <see langword="null"/> when deleted.
    /// </summary>
    public Task<WalletAddressFailure?> DeleteWalletAddress(Guid accountId, Guid addressId, CancellationToken token);
}
