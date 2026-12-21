using EvilBrains.EvilStock.Api.Contract.SourceKeys;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Business.Wallets.NodeReal;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Domain.Wallets.NodeReal;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices;
using EvilBrains.EvilStock.Tests.Trading212;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.SourceKeys;

public class SourceKeyServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly List<ApplicationDbContext> contexts = [];

    private string connectionString = null!;

    private FakeTrading212Client trading212 = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("source_keys");
    }

    [SetUp]
    public async Task ClearKeys()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.SourceKeys.ExecuteDeleteAsync();

        this.trading212 = new FakeTrading212Client();
    }

    [TearDown]
    public async Task DisposeContexts()
    {
        foreach (var context in this.contexts)
            await context.DisposeAsync();

        this.contexts.Clear();
    }

    [Test]
    public async Task AnAcceptedKeyIsSavedEncryptedAndReadBack()
    {
        var outcome = await this.Service().SaveTrading212Key(new Trading212KeySave { ApiKey = " key-abcdef123 ", ApiSecret = "secret-xyz" }, CancellationToken.None);
        var list = await this.Service().ListSourceKeys(CancellationToken.None);
        var secret = await this.Store().FindSourceSecret(KeySource.Trading212, CancellationToken.None);
        (KeySource, string?, DateTime?, bool)[] expected = [(KeySource.Trading212, "123", Now.UtcDateTime, false), (KeySource.NodeReal, null, null, false)];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(SourceKeySaveOutcome.Saved));
            Assert.That(list.Items.Select(static item => (item.Source, item.Hint, item.Saved, item.Unreadable)), Is.EqualTo(expected));
            Assert.That((secret?.ApiKey, secret?.ApiSecret), Is.EqualTo(("key-abcdef123", "secret-xyz")), "the key is saved trimmed");
        }
    }

    [Test]
    public async Task ASecondKeyReplacesTheFirst()
    {
        await Task.WhenAll(
            this.Service().SaveNodeRealKey(new NodeRealKeySave { ApiKey = "first111" }, CancellationToken.None),
            this.Service().SaveNodeRealKey(new NodeRealKeySave { ApiKey = "second222" }, CancellationToken.None));
        await this.Service().SaveNodeRealKey(new NodeRealKeySave { ApiKey = "third333" }, CancellationToken.None);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var hints = await context.SourceKeys
            .Select(static key => key.Hint)
            .ToListAsync();

        Assert.That(hints, Is.EqualTo(["333"]), "a source keeps one key, the last saved");
    }

    [Test]
    public async Task ARefusedUnreachableOrMalformedKeyIsNotSaved()
    {
        this.trading212.AcceptsKey = false;
        var refused = await this.Service().SaveTrading212Key(new Trading212KeySave { ApiKey = "key", ApiSecret = "secret" }, CancellationToken.None);

        this.trading212.AcceptsKey = null;
        var unreachable = await this.Service().SaveTrading212Key(new Trading212KeySave { ApiKey = "key", ApiSecret = "secret" }, CancellationToken.None);

        var malformed = await this.Service().SaveNodeRealKey(new NodeRealKeySave { ApiKey = "key with/slash" }, CancellationToken.None);
        var unencrypted = await this.Service(encryptionKey: null).SaveNodeRealKey(new NodeRealKeySave { ApiKey = "key" }, CancellationToken.None);

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                new[] { refused, unreachable, malformed, unencrypted },
                Is.EqualTo([SourceKeySaveOutcome.Rejected, SourceKeySaveOutcome.Unreachable, SourceKeySaveOutcome.Invalid, SourceKeySaveOutcome.NoEncryptionKey]));
            Assert.That(await context.SourceKeys.AnyAsync(), Is.False);
        }
    }

    [Test]
    public async Task AKeyOfAnotherDeploymentKeyIsUnreadableAndCanBeDeleted()
    {
        await this.Service().SaveNodeRealKey(new NodeRealKeySave { ApiKey = "abcdef123456" }, CancellationToken.None);

        var other = this.Service(EncryptionKeys.Of(9));
        var list = await other.ListSourceKeys(CancellationToken.None);
        var check = await other.CheckSourceKey(KeySource.NodeReal, CancellationToken.None);
        var deleted = await other.DeleteSourceKey(KeySource.NodeReal, CancellationToken.None);
        var again = await other.DeleteSourceKey(KeySource.NodeReal, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.Items.Single(static item => item.Source == KeySource.NodeReal).Unreadable, Is.True);
            Assert.That(check, Is.EqualTo(SourceKeyCheckOutcome.NotSet), "a key that cannot be read is not used");
            Assert.That((deleted, again), Is.EqualTo((SourceKeyDeleteOutcome.Deleted, SourceKeyDeleteOutcome.NotSet)));
        }
    }

    private SourceKeyService Service(string? encryptionKey = "default")
    {
        var context = this.CreateContext();
        var cipher = Cipher(encryptionKey);

        return new SourceKeyService(
            context,
            TestUserContext.Default(),
            cipher,
            new SourceKeyStore(context, cipher, NullLogger<SourceKeyStore>.Instance),
            this.trading212,
            new AcceptingNodeReal(),
            new Trading212DownloadSignal(),
            new FixedClock(Now),
            NullLogger<SourceKeyService>.Instance);
    }

    private SourceKeyStore Store()
    {
        var cipher = Cipher("default");

        return new SourceKeyStore(this.CreateContext(), cipher, NullLogger<SourceKeyStore>.Instance);
    }

    private static SourceKeyCipher Cipher(string? encryptionKey)
    {
        var key = string.Equals(encryptionKey, "default", StringComparison.Ordinal) ? EncryptionKeys.Of(1) : encryptionKey;

        return new SourceKeyCipher(Options.Create(new SourceKeyOptions { EncryptionKey = key }));
    }

    private ApplicationDbContext CreateContext()
    {
        var context = TestDatabase.CreateContext(this.connectionString);

        this.contexts.Add(context);

        return context;
    }

    private sealed class AcceptingNodeReal : INodeRealClient
    {
        public Task<bool> CheckKey(string key, CancellationToken token) => Task.FromResult(true);

        public Task<NodeRealPage> ListTransfers(NodeRealChain chain, string address, NodeRealDirection direction, IReadOnlyList<string>? contracts, string? pageKey, CancellationToken token) => throw new NotSupportedException();

        public Task<NodeRealReceipt> GetReceipt(NodeRealChain chain, string hash, CancellationToken token) => throw new NotSupportedException();

        public Task<string> GetBalance(NodeRealChain chain, string address, CancellationToken token) => throw new NotSupportedException();

        public Task<string> GetTokenBalance(NodeRealChain chain, string contract, string address, CancellationToken token) => throw new NotSupportedException();
    }
}
