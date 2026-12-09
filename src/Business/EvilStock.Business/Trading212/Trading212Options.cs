namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// Without the key and the secret the source is off. Blank counts as unset: compose's <c>${VAR:-}</c> hands over an
/// empty string. A class, so no generated text prints the secret.
/// </summary>
public sealed class Trading212Options
{
    public const string Section = "EvilBrains:EvilStock:Trading212";

    public static readonly Uri LiveUrl = new("https://live.trading212.com/");

    public static readonly Uri DemoUrl = new("https://demo.trading212.com/");

    public string? ApiKey
    {
        get;
        init => field = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public string? ApiSecret
    {
        get;
        init => field = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public Uri BaseUrl { get; init; } = LiveUrl;

    public string AccountName { get; init; } = "Invest";

    public string CashPortfolioName { get; init; } = "Mimo Pies";

    public TimeSpan Interval { get; init; } = TimeSpan.FromHours(1);

    public bool Configured => this.ApiKey is not null && this.ApiSecret is not null;
}
