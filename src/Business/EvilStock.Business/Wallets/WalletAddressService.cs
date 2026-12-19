using EvilBrains.EvilStock.Api.Contract.Wallets;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Wallets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// An address is logged by its id only.
/// </summary>
internal sealed class WalletAddressService(ApplicationDbContext dbContext, ISourceKeyCipher cipher, ILogger<WalletAddressService> logger) : IWalletAddressService
{
    public async Task<WalletAddressesResult> ListWalletAddresses(Guid accountId, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        var stored = await dbContext.WalletAddresses
            .Where(address => address.AccountId == accountId)
            .Select(static address => new { address.Id, address.Network, address.Address, address.EncryptedKey })
            .ToListAsync(token);

        return stored
            .Select(address => new WalletAddressItem
            {
                Id = address.Id,
                Network = address.Network,
                Address = address.EncryptedKey is { } encrypted
                    ? cipher.DecryptText(encrypted, BitcoinKeys.Associated(address.Id)) ?? BitcoinKeys.Unreadable
                    : address.Address,
            })
            .OrderBy(static address => address.Network)
            .ThenBy(static address => address.Address, StringComparer.Ordinal)
            .ThenBy(static address => address.Id)
            .ToList();
    }

    public async Task<WalletAddressResult> AddWalletAddress(Guid accountId, WalletAddressCreate request, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        if (WalletAddressFormat.CanonicalOrDefault(request.Network, request.Address) is not { } canonical)
            return WalletAddressFailure.InvalidAddress;

        var encrypts = request.Network == WalletNetwork.Bitcoin && cipher.Configured;
        var fingerprint = BitcoinKeys.Fingerprint(canonical);

        // Checked first, so a duplicate does not fail an insert whose logged parameters hold the address.
        if (await dbContext.WalletAddresses.AnyAsync(address => address.Network == request.Network && (address.Address == canonical || address.Address == fingerprint), token))
            return WalletAddressFailure.DuplicateAddress;

        var id = Guid.CreateVersion7();
        var address = new WalletAddress
        {
            Id = id,
            AccountId = accountId,
            Network = request.Network,
            Address = encrypts ? fingerprint : canonical,
            EncryptedKey = encrypts ? cipher.EncryptText(canonical, BitcoinKeys.Associated(id)) : null,
        };

        dbContext.WalletAddresses.Add(address);

        try
        {
            await dbContext.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return WalletAddressFailure.DuplicateAddress;
        }

        return new WalletAddressItem { Id = address.Id, Network = address.Network, Address = canonical };
    }

    public async Task EncryptBitcoinKeys(CancellationToken token)
    {
        if (!cipher.Configured)
            return;

        var plain = await dbContext.WalletAddresses
            .Where(static address => address.Network == WalletNetwork.Bitcoin && address.EncryptedKey == null)
            .Select(static address => new { address.Id, address.Address })
            .ToListAsync(token);

        foreach (var address in plain)
        {
            var encrypted = cipher.EncryptText(address.Address, BitcoinKeys.Associated(address.Id));
            var fingerprint = BitcoinKeys.Fingerprint(address.Address);

            await dbContext.WalletAddresses
                .Where(stored => stored.Id == address.Id && stored.EncryptedKey == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static stored => stored.EncryptedKey, encrypted).SetProperty(static stored => stored.Address, fingerprint), token);
        }

        if (plain.Count > 0)
            logger.LogInformation("Encrypted {Count} Bitcoin account keys", plain.Count);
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
