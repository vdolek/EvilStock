namespace EvilBrains.EvilStock.Business.Wallets;

public sealed class WalletOptions
{
    public const string Section = "EvilBrains:EvilStock:Wallets";

    public TimeSpan Interval { get; init; } = TimeSpan.FromHours(1);

    /// <summary>
    /// The least time between two requests to one public source.
    /// </summary>
    public TimeSpan RequestSpacing { get; init; } = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// The API key of NodeReal, which BNB Smart Chain is read from; without it the network is not read.
    /// </summary>
    public string? NodeRealApiKey { get; init; }
}
