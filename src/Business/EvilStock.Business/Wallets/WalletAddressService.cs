using EvilBrains.EvilStock.Api.Contract.Wallets;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// An address is logged by its id only.
/// </summary>
internal sealed class WalletAddressService(ApplicationDbContext dbContext, ILogger<WalletAddressService> logger) : IWalletAddressService
{
    public async Task<WalletAddressesResult> ListWalletAddresses(Guid accountId, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        return await dbContext.WalletAddresses
            .Where(address => address.AccountId == accountId)
            .OrderBy(static address => address.Network)
            .ThenBy(static address => address.Address)
            .Select(static address => new WalletAddressItem { Id = address.Id, Network = address.Network, Address = address.Address })
            .ToListAsync(token);
    }

    public async Task<WalletAddressResult> AddWalletAddress(Guid accountId, WalletAddressCreate request, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        if (WalletAddressFormat.CanonicalOrDefault(request.Network, request.Address) is not { } canonical)
            return WalletAddressFailure.InvalidAddress;

        // Checked first, so a duplicate does not fail an insert whose logged parameters hold the address.
        if (await dbContext.WalletAddresses.AnyAsync(address => address.Network == request.Network && address.Address == canonical, token))
            return WalletAddressFailure.DuplicateAddress;

        var address = new WalletAddress { AccountId = accountId, Network = request.Network, Address = canonical };

        dbContext.WalletAddresses.Add(address);

        try
        {
            await dbContext.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return WalletAddressFailure.DuplicateAddress;
        }

        logger.LogInformation("Wallet address {AddressId} was added to account {AccountId}", address.Id, accountId);

        return new WalletAddressItem { Id = address.Id, Network = address.Network, Address = address.Address };
    }

    public async Task<WalletAddressFailure?> DeleteWalletAddress(Guid accountId, Guid addressId, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        var deleted = await dbContext.WalletAddresses
            .Where(address => address.Id == addressId && address.AccountId == accountId)
            .ExecuteDeleteAsync(token);

        if (deleted == 0)
            return WalletAddressFailure.AddressNotFound;

        logger.LogInformation("Wallet address {AddressId} of account {AccountId} was deleted", addressId, accountId);

        return null;
    }

    private async Task<WalletAddressFailure?> AccountFailure(Guid accountId, CancellationToken token)
    {
        var platform = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (platform is null)
            return WalletAddressFailure.AccountNotFound;

        return platform == Platform.Trezor ? null : WalletAddressFailure.NotTrezorAccount;
    }
}
