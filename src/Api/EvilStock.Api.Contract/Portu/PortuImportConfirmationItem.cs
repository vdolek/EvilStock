namespace EvilBrains.EvilStock.Api.Contract.Portu;

/// <summary>
/// A file that lacks rows stored from its days; nothing of it is saved until the user confirms it.
/// </summary>
public sealed record PortuImportConfirmationItem
{
    public const int ShownRows = 3;

    /// <summary>
    /// How many stored rows the file lacks.
    /// </summary>
    public required int MissingRows { get; init; }

    /// <summary>
    /// The oldest <see cref="ShownRows"/> of them, by day.
    /// </summary>
    public required IReadOnlyList<PortuMissingRowItem> Missing { get; init; }

    /// <summary>
    /// The rows of the file not stored yet.
    /// </summary>
    public required int NewRows { get; init; }
}
