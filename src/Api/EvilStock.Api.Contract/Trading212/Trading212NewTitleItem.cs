namespace EvilBrains.EvilStock.Api.Contract.Trading212;

public sealed record Trading212NewTitleItem
{
    /// <summary>
    /// What <see cref="Trading212EventSave.ToTitle"/> names the title by.
    /// </summary>
    public required string Value { get; init; }

    public required string Symbol { get; init; }
}
