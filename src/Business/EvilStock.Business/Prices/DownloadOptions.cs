namespace EvilBrains.EvilStock.Business.Prices;

public sealed record DownloadOptions
{
    public const string Section = "EvilBrains:EvilStock:Downloads";

    public bool Enabled { get; init; } = true;

    public TimeSpan Interval { get; init; } = TimeSpan.FromHours(1);
}
