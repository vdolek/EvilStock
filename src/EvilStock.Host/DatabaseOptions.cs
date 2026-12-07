namespace EvilBrains.EvilStock.Host;

internal sealed record DatabaseOptions
{
    public const string Section = "EvilBrains:EvilStock:Database";

    public bool MigrateOnStartup { get; init; } = true;
}
