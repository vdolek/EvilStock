using EvilBrains.EvilStock.Api.Contract.Wallets;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.SourceKeys;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class WalletAddressServiceTests
{
    private const string Lower = "0xfb6916095ca1df60bb79ce92ce3ea74c37c5d359";

    private const string Checksummed = "0xfB6916095ca1df60bB79Ce92cE3Ea74c37c5d359";

    private const string Zpub = "zpub6rFR7y4Q2AijBEqTUquhVz398htDFrtymD9xYYfG1m4wAcvPhXNfE3EfH1r1ADqtfSdVCToUG868RvUUkgDKf31mGDtKsAYz2oz2AGutZYs";

    private static readonly SourceKeyCipher Unconfigured = Cipher(encryptionKey: null);

    private static readonly SourceKeyCipher Deployment = Cipher(EncryptionKeys.Of(1));

    private static readonly SourceKeyCipher OtherDeployment = Cipher(EncryptionKeys.Of(2));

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
            Assert.That(otherNetwork.Value, Is.TypeOf<WalletAddressItem>(), "an address is unique per network");
        }
    }

    [Test]
    public async Task OnlyATrezorAccountTakesAnAddressOfItsNetwork()
    {
        var trezor = await this.CreateAccount(Platform.Trezor, "Trezor");
        var revolut = await this.CreateAccount(Platform.Revolut, "Revolut");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Add(revolut, WalletNetwork.Ethereum, Lower)).Value, Is.EqualTo(WalletAddressFailure.NotTrezorAccount), "only a Trezor account has addresses");
            Assert.That((await this.Add(trezor, WalletNetwork.Solana, Lower)).Value, Is.EqualTo(WalletAddressFailure.InvalidAddress), "an address fits its network");
        }
    }

    [Test]
    public async Task AnAccountListsAndDeletesOnlyItsOwnAddressesByNetworkThenAddress()
    {
        var first = await this.CreateAccount(Platform.Trezor, "První");
        var second = await this.CreateAccount(Platform.Trezor, "Druhý");

        var solana = (WalletAddressItem)(await this.Add(first, WalletNetwork.Solana, "3LXpVbGuTT5R7XH6xePeBJb753AgEKKCrbgGgetUc3ZH")).Value!;
        var ethereum = (WalletAddressItem)(await this.Add(first, WalletNetwork.Ethereum, Checksummed)).Value!;
        var other = (WalletAddressItem)(await this.Add(second, WalletNetwork.Ethereum, "0x5aAeb6053F3E94C9b9A09f33669435E7Ef1BeAed")).Value!;

        var foreign = await this.Run(async service => await service.DeleteWalletAddress(first, other.Id, CancellationToken.None));
        var listed = await this.Run(async service => await service.ListWalletAddresses(first, CancellationToken.None));
        var deleted = await this.Run(async service => await service.DeleteWalletAddress(first, ethereum.Id, CancellationToken.None));
        var remaining = await this.Run(async service => await service.ListWalletAddresses(second, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(foreign, Is.EqualTo(WalletAddressFailure.AddressNotFound), "an account deletes only its own address");
            Assert.That(listed.Value, Is.EqualTo([ethereum, solana]).AsCollection);
            Assert.That(deleted, Is.Null);
            Assert.That(remaining.Value, Is.EqualTo([other]).AsCollection);
        }
    }

    [Test]
    public async Task ABitcoinAccountKeyIsStoredEncryptedAndReadOnlyWithTheDeploymentsKey()
    {
        var first = await this.CreateAccount(Platform.Trezor, "První");
        var second = await this.CreateAccount(Platform.Trezor, "Druhý");

        var added = (WalletAddressItem)(await this.Add(first, WalletNetwork.Bitcoin, Zpub, Deployment)).Value!;
        var again = await this.Add(second, WalletNetwork.Bitcoin, Zpub, Deployment);
        var listed = await this.Run(async service => await service.ListWalletAddresses(first, CancellationToken.None), Deployment);
        var foreign = await this.Run(async service => await service.ListWalletAddresses(first, CancellationToken.None), OtherDeployment);
        var stored = await this.StoredAddresses();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(added.Address, Is.EqualTo(Zpub));
            Assert.That(again.Value, Is.EqualTo(WalletAddressFailure.DuplicateAddress), "an encrypted key is entered once");
            Assert.That(listed.Value, Is.EqualTo([added]).AsCollection);
            Assert.That(((IReadOnlyList<WalletAddressItem>)foreign.Value!)[0].Address, Is.Null, "another deployment key reads no key");
            Assert.That(stored.Single().Address, Does.Not.Contain(Zpub[4..20]), "the database holds no part of the key in plain text");
            Assert.That(stored.Single().EncryptedKey, Is.Not.Null);
        }
    }

    [Test]
    public async Task OnlyBitcoinKeysStoredInPlainTextAreEncryptedOnceTheDeploymentHasAKey()
    {
        var accountId = await this.CreateAccount(Platform.Trezor, "Trezor");

        await this.Add(accountId, WalletNetwork.Bitcoin, Zpub, Unconfigured);
        await this.Add(accountId, WalletNetwork.Ethereum, Lower, Deployment);

        await this.EncryptBitcoinKeys(Unconfigured);
        var beforeKey = await this.StoredAddresses();

        await this.EncryptBitcoinKeys(Deployment);
        var afterKey = await this.StoredAddresses();
        var listed = await this.Run(async service => await service.ListWalletAddresses(accountId, CancellationToken.None), Deployment);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(beforeKey.Select(static address => address.Address), Is.EquivalentTo([Zpub, Checksummed]), "without a deployment key the key stays readable");
            Assert.That(afterKey.Single(static address => address.Network == WalletNetwork.Bitcoin).EncryptedKey, Is.Not.Null);
            Assert.That(afterKey.Single(static address => address.Network == WalletNetwork.Ethereum).Address, Is.EqualTo(Checksummed), "only a Bitcoin key is encrypted");
            Assert.That(((IReadOnlyList<WalletAddressItem>)listed.Value).Select(static address => address.Address), Is.EqualTo([Zpub, Checksummed]).AsCollection);
        }
    }

    [Test]
    public async Task AKeyEnteredAgainWithoutTheDeploymentKeyGivesWayToTheEncryptedOne()
    {
        var first = await this.CreateAccount(Platform.Trezor, "První");
        var second = await this.CreateAccount(Platform.Trezor, "Druhý");

        await this.Add(first, WalletNetwork.Bitcoin, Zpub, Deployment);
        await this.Add(second, WalletNetwork.Bitcoin, Zpub, Unconfigured);
        await this.EncryptBitcoinKeys(Deployment);

        var stored = await this.StoredAddresses();

        Assert.That(stored.Select(static address => address.EncryptedKey is not null), Is.EqualTo([true]).AsCollection, "the encrypted copy stays alone and no key stays in plain text");
    }

    private static SourceKeyCipher Cipher(string? encryptionKey)
    {
        return new SourceKeyCipher(Options.Create(new SourceKeyOptions { EncryptionKey = encryptionKey }));
    }

    private async Task<T> Run<T>(Func<WalletAddressService, Task<T>> action, SourceKeyCipher? cipher = null)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new WalletAddressService(context, cipher ?? Unconfigured, NullLogger<WalletAddressService>.Instance);

        return await action(service);
    }

    private async Task EncryptBitcoinKeys(SourceKeyCipher cipher)
    {
        // As the host runs it at startup: as no user.
        await using var context = TestDatabase.CreateContext(this.connectionString, new TestUserContext());

        await new WalletAddressService(context, cipher, NullLogger<WalletAddressService>.Instance).EncryptBitcoinKeys(CancellationToken.None);
    }

    private async Task<WalletAddressResult> Add(Guid accountId, WalletNetwork network, string address, SourceKeyCipher? cipher = null)
    {
        return await this.Run(async service => await service.AddWalletAddress(accountId, new WalletAddressCreate { Network = network, Address = address }, CancellationToken.None), cipher);
    }

    private async Task<List<WalletAddress>> StoredAddresses()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.WalletAddresses.AsNoTracking().ToListAsync();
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
