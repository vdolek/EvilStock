using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A portfolio with its account and platform; an automatic one sells by itself (a Pie, a managed portfolio).
/// </summary>
public sealed record TaxPortfolio(Guid PortfolioId, Guid AccountId, Platform Platform, bool Automatic);
