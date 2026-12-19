using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The rewards of one kind in a year in CZK, of every platform for staking and of one giver for gifts: how many were
/// credited, their income, whether the limit exempted them, the income taxable in full above it, its tax and whether
/// they come from a source abroad.
/// </summary>
public sealed record TaxRewardRow(
    TaxRewardKind Kind,
    IReadOnlyList<Platform> Platforms,
    int Count,
    decimal Income,
    decimal Limit,
    bool Exempt,
    decimal TaxableIncome,
    decimal Tax,
    bool Abroad);
