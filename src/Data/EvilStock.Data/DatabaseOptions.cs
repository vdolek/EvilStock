namespace EvilBrains.EvilStock.Data;

public sealed record DatabaseOptions
{
    public const string Section = "EvilBrains:EvilStock:Database";

    public bool MigrateOnStartup { get; init; } = true;

    /// <summary>
    /// The schema holding every table, the migrations history included. An administrator creates it beforehand.
    /// </summary>
    public string Schema { get; init; } = "public";
}
