namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// An amount in the currency asset <c>CurrencyId</c>.
/// </summary>
public sealed record TaxAmount(Guid CurrencyId, decimal Amount);
