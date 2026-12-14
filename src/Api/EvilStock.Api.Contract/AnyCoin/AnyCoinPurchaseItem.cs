namespace EvilBrains.EvilStock.Api.Contract.AnyCoin;

/// <summary>
/// A purchase waiting for its arrival in the wallet.
/// </summary>
public sealed record AnyCoinPurchaseItem
{
    public required DateOnly Day { get; init; }

    public required string Symbol { get; init; }
}
