namespace EvilBrains.EvilStock.Api.Contract.Prices;

public sealed record PriceDownloadItem
{
    /// <summary>
    /// Another instance was downloading, or the last download started less than a minute ago; nothing ran.
    /// </summary>
    public required bool Skipped { get; init; }

    public required IReadOnlyList<PriceDownloadSourceItem> Sources { get; init; }
}
