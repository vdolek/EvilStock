namespace EvilBrains.EvilStock.Api.Contract.Hosting;

/// <summary>
/// The build the application comes from. A local build knows no dates.
/// </summary>
public sealed record VersionItem
{
    public required string Version { get; init; }

    /// <summary>
    /// The full hash; null where the build ran outside a repository.
    /// </summary>
    public string? Commit { get; init; }

    public DateTime? CommittedAt { get; init; }

    public DateTime? BuiltAt { get; init; }
}
