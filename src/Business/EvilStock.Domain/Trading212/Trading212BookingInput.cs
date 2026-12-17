namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// The items not stored before, every cash transaction read, the Pies, the stored holdings, the splits not booked
/// before, the tickers whose instrument is neither a stock nor an ETF and the tickers the cash portfolio holds.
/// </summary>
public sealed record Trading212BookingInput(
    IReadOnlyList<Trading212OrderItem> Orders,
    IReadOnlyList<Trading212Dividend> Dividends,
    IReadOnlyList<Trading212CashTransaction> Transactions,
    IReadOnlyList<Trading212CashTransaction> ReadTransactions,
    IReadOnlyList<Trading212PieComposition> Pies,
    IReadOnlyList<Trading212Holding> Holdings,
    IReadOnlyList<Trading212Split> Splits,
    IReadOnlySet<string> Unsupported,
    IReadOnlySet<string> CashHeld);
