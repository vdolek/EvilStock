namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The profit of a selection over a range split by currency part into its price, its income and fees, and the move of
/// the ČNB rate; <c>FxDays</c> is the rate effect summed up to each day of the range.
/// </summary>
public sealed record CurrencyEffect(
    decimal Profit,
    decimal Price,
    decimal Income,
    decimal Fx,
    IReadOnlyList<decimal> FxDays,
    IReadOnlyList<CurrencyEffectPart> Parts);
