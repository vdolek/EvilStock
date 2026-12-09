namespace EvilBrains.EvilStock.Domain.Trading212;

public sealed record Trading212BookingResult(IReadOnlyList<PlannedTransaction> Transactions, IReadOnlyList<string> Warnings, IReadOnlyList<Trading212Unstored> Unstored);
