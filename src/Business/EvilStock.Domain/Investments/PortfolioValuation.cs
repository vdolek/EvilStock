namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The value in CZK of the assets a portfolio holds with a price, and the assets it holds without one, which count zero.
/// </summary>
internal readonly record struct PortfolioValuation(decimal Value, IReadOnlyList<int> WithoutPrice);
