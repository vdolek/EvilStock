namespace EvilBrains.EvilStock.Api.Contract.Hosting;

/// <summary>
/// The environment the application runs in.
/// </summary>
public sealed record EnvironmentItem
{
    /// <summary>
    /// <c>Production</c>, <c>Staging</c> or <c>Development</c>.
    /// </summary>
    public required string Name { get; init; }

    public required bool IsProduction { get; init; }
}
