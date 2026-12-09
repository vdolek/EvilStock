namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// An item of a history as read and as it came; <c>Known</c> once stored before.
/// </summary>
internal sealed record Trading212Item<T>(T Value, string Raw)
{
    public bool Known { get; init; }
}
