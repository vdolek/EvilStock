namespace EvilBrains.EvilStock.Api.Contract.Shares;

public static class ShareLimits
{
    public const int MaxQuantity = 1_000_000;

    public const string MaxAmount = "1000000";

    /// <summary>
    /// Of a price and a fee in US dollars.
    /// </summary>
    public const int MaxDecimals = 6;
}
