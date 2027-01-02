namespace EvilBrains.EvilStock.Api.Contract.Shares;

/// <summary>
/// The employee shares of an account: the entries newest first and the shares held after the last of them.
/// </summary>
public sealed record ShareEntriesItem
{
    public required decimal Held { get; init; }

    public required IReadOnlyList<ShareEntryItem> Entries { get; init; }

    /// <summary>
    /// The last stored close of the stock in its currency, and its day; none before the first download.
    /// </summary>
    public decimal? Price { get; init; }

    public DateOnly? PriceDay { get; init; }

    /// <summary>
    /// The koruna value of the stock's currency on the price's day; one for the koruna.
    /// </summary>
    public decimal? Rate { get; init; }

    /// <summary>
    /// The shares held at the price and the rate, in koruna.
    /// </summary>
    public decimal? Value { get; init; }
}
