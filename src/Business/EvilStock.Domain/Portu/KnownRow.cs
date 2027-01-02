namespace EvilBrains.EvilStock.Domain.Portu;

/// <summary>
/// A row imported before, by its portfolio and dedupe key.
/// </summary>
public sealed record KnownRow(Guid TransactionId, Guid PortfolioId, string DedupeKey, DateOnly Day);
