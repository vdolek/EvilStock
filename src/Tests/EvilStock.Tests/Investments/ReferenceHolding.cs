namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// An asset a <see cref="ReferenceSelection"/> holds at its last day; cash carries no cost.
/// </summary>
internal sealed record ReferenceHolding(decimal Quantity, decimal Cost, decimal Value);
