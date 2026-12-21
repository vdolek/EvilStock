using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// Today's value of the selection's assets of one kind.
/// </summary>
public sealed record KindValue(AssetKind Kind, decimal Value);
