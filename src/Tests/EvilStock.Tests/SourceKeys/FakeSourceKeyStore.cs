using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Domain.SourceKeys;

namespace EvilBrains.EvilStock.Tests.SourceKeys;

/// <summary>
/// Answers the keys set on it.
/// </summary>
internal sealed class FakeSourceKeyStore : ISourceKeyStore
{
    public Dictionary<KeySource, SourceSecret> Secrets { get; } = [];

    public static FakeSourceKeyStore With(KeySource source, string apiKey, string? apiSecret = null)
    {
        var store = new FakeSourceKeyStore();

        store.Secrets[source] = new SourceSecret { ApiKey = apiKey, ApiSecret = apiSecret };

        return store;
    }

    public Task<SourceSecret?> FindSourceSecret(KeySource source, CancellationToken token)
    {
        return Task.FromResult(this.Secrets.GetValueOrDefault(source));
    }
}
