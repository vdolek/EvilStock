using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// What one transaction did on its day: the assets it moved, its value of the day, the cost a transfer moved and the income or fee it is.
/// </summary>
internal sealed record ReferenceBooking(Guid PortfolioId, Guid? OtherPortfolioId, TransactionKind Kind, decimal Market, decimal CostMoved, decimal Income, IReadOnlyList<Guid> Assets);
