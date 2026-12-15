using EvilBrains.EvilStock.Domain.SourceKeys;

namespace EvilBrains.EvilStock.Business.SourceKeys;

/// <summary>
/// Reads the saved key of a source for the clients that call it.
/// </summary>
internal interface ISourceKeyStore
{
    /// <summary>
    /// The saved key, or none when no key is saved or it cannot be read.
    /// </summary>
    public Task<SourceSecret?> FindSourceSecret(KeySource source, CancellationToken token);
}
