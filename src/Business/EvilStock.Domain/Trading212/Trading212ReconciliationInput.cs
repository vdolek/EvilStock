namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// The stored balances of the account and what the source reports; <c>Pies</c> is empty when they could not be read.
/// </summary>
public sealed record Trading212ReconciliationInput(
    IReadOnlyList<Trading212Balance> Balances,
    IReadOnlyList<Trading212PieDetail> Pies,
    bool PiesRead,
    IReadOnlyList<Trading212Position> Positions,
    Trading212Summary Summary,
    string CashPortfolioName);
