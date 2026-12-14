using EvilBrains.EvilStock.Api.Contract.Wallets;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class WalletAddressServiceTests
{
    private const string Lower = "0xfb6916095ca1df60bb79ce92ce3ea74c37c5d359";

    private const string Checksummed = "0xfB6916095ca1df60bB79Ce92cE3Ea74c37c5d359";

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("wallet_address");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.WalletAddresses.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
    }

    [Test]
    public async Task AnAddressIsStoredInItsCanonicalFormOncePerNetworkAcrossAccounts()
    {
        var first = await this.CreateAccount(Platform.Trezor, "První");
        var second = await this.CreateAccount(Platform.Trezor, "Druhý");

        var added = await this.Add(first, WalletNetwork.Ethereum, Lower);
        var again = await this.Add(second, WalletNetwork.Ethereum, Checksummed);
        var otherNetwork = await this.Add(second, WalletNetwork.BnbSmartChain, Lower);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(((WalletAddressItem)added.Value).Address, Is.EqualTo(Checksummed), "an EVM address is stored with its checksum");
            Assert.That(again.Value, Is.EqualTo(WalletAddressFailure.DuplicateAddress), "an address of a network is entered once");
            Assert.That(otherNetwork.Value, Is.TypeOf<WalletAddressItem>());
        }
    }

    [Test]
    public async Task OnlyATrezorAccountTakesAnAddressOfItsNetwork()
    {
        var trezor = await this.CreateAccount(Platform.Trezor, "Trezor");
        var revolut = await this.CreateAccount(Platform.Revolut, "Revolut");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Add(revolut, WalletNetwork.Ethereum, Lower)).Value, Is.EqualTo(WalletAddressFailure.NotTrezorAccount));
            Assert.That((await this.Add(trezor, WalletNetwork.Solana, Lower)).Value, Is.EqualTo(WalletAddressFailure.InvalidAddress));
            Assert.That((await this.Add(Guid.NewGuid(), WalletNetwork.Ethereum, Lower)).Value, Is.EqualTo(WalletAddressFailure.AccountNotFound));
        }
    }

    private async Task<WalletAddressResult> Add(Guid accountId, WalletNetwork network, string address)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new WalletAddressService(context, NullLogger<WalletAddressService>.Instance);

        return await service.AddWalletAddress(accountId, new WalletAddressCreate { Network = network, Address = address }, CancellationToken.None);
    }

    private async Task<Guid> CreateAccount(Platform platform, string name)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = platform, Name = name };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }
}
