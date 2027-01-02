namespace EvilBrains.EvilStock.Api.Contract.Trading212;

public sealed record Trading212EventItem
{
    /// <summary>
    /// None while the event waits.
    /// </summary>
    public required Guid? Id { get; init; }

    public required DateOnly Day { get; init; }

    public required string AccountName { get; init; }

    public required string CashCurrency { get; init; }

    /// <summary>
    /// What the account held before the day of the event.
    /// </summary>
    public required IReadOnlyList<Trading212HeldTitleItem> HeldTitles { get; init; }

    public required IReadOnlyList<Trading212NewTitleItem> NewTitles { get; init; }

    /// <summary>
    /// What the user entered, or for a waiting event what its items suggest.
    /// </summary>
    public required Trading212EventSave Entry { get; init; }
}
