namespace EvilBrains.EvilStock.Api.Contract.SourceKeys;

public sealed record SourceKeyListItem
{
    /// <summary>
    /// Whether the deployment has the key that encrypts the keys of the sources; without it no key is saved.
    /// </summary>
    public required bool EncryptionConfigured { get; init; }

    public required IReadOnlyList<SourceKeyItem> Items { get; init; }
}
