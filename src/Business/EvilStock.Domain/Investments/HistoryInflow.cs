namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A deposit, or a transfer from a portfolio outside the selection, at its value of the day in CZK;
/// <c>SourcePortfolioId</c> names the portfolio of a paired transfer.
/// </summary>
public sealed record HistoryInflow(DateOnly Day, Guid PortfolioId, Guid? SourcePortfolioId, decimal Amount);
