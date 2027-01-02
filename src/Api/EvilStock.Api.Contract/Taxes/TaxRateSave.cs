using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The rate kind the user chose for a year.
/// </summary>
public sealed record TaxRateSave
{
    public required TaxRateKind Kind { get; init; }
}
