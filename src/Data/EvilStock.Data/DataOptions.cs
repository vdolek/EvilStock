namespace EvilBrains.EvilStock.Data;

public sealed record DataOptions
{
    public const string Section = "EvilBrains:EvilStock";

    public string? ConnectionString { get; init; }
}
