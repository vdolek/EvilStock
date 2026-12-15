namespace EvilBrains.EvilStock.Business.SourceKeys;

/// <summary>
/// The key of a source and, for Trading 212, its secret. A class, so no generated text prints them.
/// </summary>
public sealed class SourceSecret
{
    public required string ApiKey { get; init; }

    public string? ApiSecret { get; init; }
}
