using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Prices;

internal static class PriceSources
{
    /// <summary>
    /// The sources of a price download, in the order it runs them.
    /// </summary>
    public static readonly DataSource[] Runs = [DataSource.Cnb, DataSource.Csu, DataSource.Yahoo];
}
