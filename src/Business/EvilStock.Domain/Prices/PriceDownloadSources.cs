using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Prices;

public static class PriceDownloadSources
{
    /// <summary>
    /// The sources a price download runs, in order; every other source brings transactions.
    /// </summary>
    public static readonly IReadOnlyList<DataSource> All = [DataSource.Cnb, DataSource.Yahoo, DataSource.Binance];

    public static readonly DataSource First = DataSource.Cnb;

    /// <summary>
    /// The source that runs last; its run is saved once the download ends.
    /// </summary>
    public static readonly DataSource Last = DataSource.Binance;
}
