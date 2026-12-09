namespace EvilBrains.EvilStock.Domain.Portu;

/// <summary>
/// The change of a holding of a portfolio on one day.
/// </summary>
public sealed record HoldingChange(string Portfolio, Guid AssetId, string Symbol, DateOnly Day, decimal Quantity);
