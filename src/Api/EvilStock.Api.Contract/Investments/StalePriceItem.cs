namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// A held asset valued at an old price: <see cref="Day"/> is the day of the newest one.
/// </summary>
public sealed record StalePriceItem
{
    public required string Symbol { get; init; }

    public required DateOnly Day { get; init; }
}
