namespace EvilBrains.EvilStock.Api.Contract.Accounts;

public sealed record PortfolioItem
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    /// <summary>
    /// The name of the coin whose symbol names the crypto portfolio; none where the price source gave no name.
    /// </summary>
    public string? CoinName { get; init; }
}
