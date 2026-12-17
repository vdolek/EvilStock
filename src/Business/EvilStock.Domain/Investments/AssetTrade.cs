namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A buy or a sale of an asset by a selected portfolio, in CZK at its value of the day: the pieces, the price of one, the
/// cash paid or received, and the profit a sale realized.
/// </summary>
public sealed record AssetTrade(DateOnly Day, Guid PortfolioId, TransactionKind Kind, decimal Quantity, decimal Price, decimal Amount, decimal Realized);
