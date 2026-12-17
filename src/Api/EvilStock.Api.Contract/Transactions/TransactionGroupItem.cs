using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Transactions;

public sealed record TransactionGroupItem
{
    public required JournalGroup Group { get; init; }

    public required int Count { get; init; }
}
