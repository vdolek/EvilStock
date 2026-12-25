using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A portfolio with its account and platform.
/// </summary>
public sealed record TaxPortfolio(Guid PortfolioId, Guid AccountId, Platform Platform);
