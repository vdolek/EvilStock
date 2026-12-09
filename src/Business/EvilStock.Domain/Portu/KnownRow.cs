namespace EvilBrains.EvilStock.Domain.Portu;

/// <summary>
/// A row imported before, by its portfolio and dedupe key.
/// </summary>
public sealed record KnownRow(Guid PortfolioId, string DedupeKey);
