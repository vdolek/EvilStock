namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A sale or an exchange of the year in CZK: the income with its fee, the cost of its lots, the fee, the exempt part of
/// the income, and the taxable income and its expenses.
/// </summary>
public sealed record TaxSale(
    Guid TransactionId,
    Guid AccountId,
    Guid PortfolioId,
    Guid AssetId,
    DateOnly Day,
    TaxDisposalKind Kind,
    decimal Quantity,
    decimal Income,
    decimal Cost,
    decimal Fee,
    decimal ExemptIncome,
    decimal TaxableIncome,
    decimal TaxableExpenses,
    TaxSaleStatus Status,
    List<TaxSaleLot> Lots);
