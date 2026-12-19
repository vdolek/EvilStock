using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The sales of securities or of crypto-assets of the year in CZK: the income counted against the limit of 100 000 Kč,
/// whether the limit exempted them, the exempt and taxable income, the expenses of the taxable part, the base and the
/// tax, and the sales, oldest first.
/// </summary>
public sealed record TaxSectionItem
{
    public required TaxCategory Category { get; init; }

    public required decimal Income { get; init; }

    public required decimal LimitIncome { get; init; }

    /// <summary>
    /// The limit of the year; none for crypto-assets before 2025.
    /// </summary>
    public decimal? Limit { get; init; }

    public required bool WithinLimit { get; init; }

    public required decimal Exempt { get; init; }

    public required decimal TaxableIncome { get; init; }

    public required decimal Expenses { get; init; }

    /// <summary>
    /// The expenses claimed, up to the taxable income.
    /// </summary>
    public required decimal ClaimableExpenses { get; init; }

    /// <summary>
    /// The expenses above the taxable income, which § 10 odst. 4 ZDP leaves unclaimed.
    /// </summary>
    public required decimal UnclaimedLoss { get; init; }

    public required decimal Base { get; init; }

    public required decimal Tax { get; init; }

    public required IReadOnlyList<TaxSaleItem> Sales { get; init; }
}
