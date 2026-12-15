using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Domain.SourceKeys;

namespace EvilBrains.EvilStock.Api.Contract.SourceKeys;

/// <summary>
/// The key of a source as the settings show it; the key itself never leaves the server.
/// </summary>
public sealed record SourceKeyItem
{
    public required KeySource Source { get; init; }

    /// <summary>
    /// When the key was saved; none without a key.
    /// </summary>
    public DateTime? Saved { get; init; }

    /// <summary>
    /// The last characters of the key; empty for a short key.
    /// </summary>
    public string? Hint { get; init; }

    /// <summary>
    /// The saved key cannot be decrypted with the key of the deployment.
    /// </summary>
    public required bool Unreadable { get; init; }

    /// <summary>
    /// The latest download that used the key: Trading 212, or the wallet download for NodeReal.
    /// </summary>
    public ImportRunItem? LastRun { get; init; }
}
