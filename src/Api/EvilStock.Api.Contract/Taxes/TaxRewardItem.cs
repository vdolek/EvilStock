using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The crypto rewards of one kind in the year in CZK, of every platform for staking and of one giver for gifts: whether
/// the limit exempted them, and above it the income taxable in full with its tax.
/// </summary>
public sealed record TaxRewardItem
{
    public required TaxRewardKind Kind { get; init; }

    public required IReadOnlyList<Platform> Platforms { get; init; }

    public required int Count { get; init; }

    public required decimal Income { get; init; }

    public required decimal Limit { get; init; }

    public required bool Exempt { get; init; }

    public required decimal TaxableIncome { get; init; }

    public required decimal Tax { get; init; }
}
