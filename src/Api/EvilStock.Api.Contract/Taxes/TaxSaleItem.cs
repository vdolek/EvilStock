using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// A sale or an exchange in CZK: the income with its fee, the cost of its lots, the fee, the result, the exempt and
/// taxable parts, the shortest and longest holding of its lots in days, its status and its lots, oldest first. The asset
/// key opens the asset's detail.
/// </summary>
public sealed record TaxSaleItem
{
    public required Guid TransactionId { get; init; }

    public required DateOnly Day { get; init; }

    public required TaxDisposalKind Kind { get; init; }

    public required string AssetKey { get; init; }

    public required string Symbol { get; init; }

    public string? Name { get; init; }

    public required Guid AccountId { get; init; }

    public required string AccountName { get; init; }

    public required Platform Platform { get; init; }

    public required Guid PortfolioId { get; init; }

    public required decimal Quantity { get; init; }

    public required decimal Income { get; init; }

    public required decimal Cost { get; init; }

    public required decimal Fee { get; init; }

    public required decimal Result { get; init; }

    public required decimal ExemptIncome { get; init; }

    public required decimal TaxableIncome { get; init; }

    public required decimal TaxableExpenses { get; init; }

    public required int HeldDaysMin { get; init; }

    public required int HeldDaysMax { get; init; }

    public required TaxSaleStatus Status { get; init; }

    public required IReadOnlyList<TaxSaleLotItem> Lots { get; init; }
}
