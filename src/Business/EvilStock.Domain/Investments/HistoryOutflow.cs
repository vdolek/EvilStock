namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A withdrawal, or a transfer to a portfolio outside the selection, at its value of the day in CZK;
/// <c>TargetPortfolioId</c> names the portfolio of a paired transfer.
/// </summary>
public sealed record HistoryOutflow(DateOnly Day, Guid PortfolioId, Guid? TargetPortfolioId, decimal Amount);
