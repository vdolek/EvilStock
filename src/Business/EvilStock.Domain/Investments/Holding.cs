namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// An asset a portfolio holds and its value in CZK; none where the asset has no price.
/// </summary>
internal readonly record struct Holding(int Asset, decimal? Value);
