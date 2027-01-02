namespace EvilBrains.EvilStock.Api.Contract.Shares;

public static class ShareLimits
{
    public const int MaxQuantity = 1_000_000;

    public const string MaxShares = "1000000";

    public const string MaxAmount = "1000000";

    /// <summary>
    /// Of a sold quantity, a price and a fee.
    /// </summary>
    public const int MaxDecimals = 6;
}
