namespace EvilBrains.EvilStock.Api.Contract.Trading212;

/// <summary>
/// The spin-offs and mergers that wait to be entered and those entered, newest first.
/// </summary>
public sealed record Trading212EventsItem
{
    public required IReadOnlyList<Trading212EventItem> Events { get; init; }
}
