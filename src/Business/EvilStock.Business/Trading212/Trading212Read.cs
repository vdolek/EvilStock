using EvilBrains.EvilStock.Domain.Trading212;

namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// What a download read: the account's state, the history items to store and every cash transaction read;
/// <c>Pies</c> is none when they could not be read. <c>Unsettled</c> holds fills too young to store, which the account's
/// state already shows.
/// </summary>
internal sealed record Trading212Read(
    Trading212Summary Summary,
    IReadOnlyList<Trading212PieDetail>? Pies,
    IReadOnlyList<Trading212Position> Positions,
    IReadOnlyList<Trading212Item<Trading212OrderItem>> Orders,
    IReadOnlyList<Trading212Item<Trading212Dividend>> Dividends,
    IReadOnlyList<Trading212Item<Trading212CashTransaction>> Transactions,
    IReadOnlyList<Trading212CashTransaction> ReadTransactions,
    bool Unsettled);
