namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The value in CZK of each asset a portfolio holds with a price, and the assets it holds without one, which count zero.
/// </summary>
internal readonly record struct PortfolioValuation(IReadOnlyList<decimal> AssetValues, IReadOnlyList<int> WithoutPrice);
