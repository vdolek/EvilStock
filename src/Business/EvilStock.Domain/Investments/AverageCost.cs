namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The cost of a holding is the weighted average of what its pieces cost.
/// </summary>
internal static class AverageCost
{
    /// <summary>
    /// The part of <paramref name="cost"/> that <paramref name="taken"/> of the <paramref name="held"/> pieces carry;
    /// all of it when they take every piece or more.
    /// </summary>
    public static decimal Share(decimal cost, decimal held, decimal taken)
    {
        return held > taken ? cost * taken / held : cost;
    }
}
