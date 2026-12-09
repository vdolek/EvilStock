namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The value of the selection in CZK; incomplete where an asset held has no price.
/// </summary>
internal readonly record struct Valuation(decimal Value, bool Complete);
