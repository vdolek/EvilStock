namespace EvilBrains.EvilStock.Api.Contract.Prices;

public sealed record PriceDownloadItem
{
    /// <summary>
    /// Another instance was downloading; nothing ran.
    /// </summary>
    public required bool Skipped { get; init; }

    public required IReadOnlyList<PriceDownloadSourceItem> Sources { get; init; }
}
