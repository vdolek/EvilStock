namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// The account the download reads; its key is saved in the settings.
/// </summary>
public sealed class Trading212Options
{
    public const string Section = "EvilBrains:EvilStock:Trading212";

    public static readonly Uri LiveUrl = new("https://live.trading212.com/");

    public static readonly Uri DemoUrl = new("https://demo.trading212.com/");

    public Uri BaseUrl { get; init; } = LiveUrl;

    public string AccountName { get; init; } = "Invest";

    public string CashPortfolioName { get; init; } = "Mimo Pies";

    public TimeSpan Interval { get; init; } = TimeSpan.FromHours(1);
}
