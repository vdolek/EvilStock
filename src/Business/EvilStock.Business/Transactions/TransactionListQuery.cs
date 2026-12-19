using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Transactions;

/// <summary>
/// The selection and the range as by the investment history, the filters, and the page of the list from one.
/// </summary>
public sealed record TransactionListQuery(
    IReadOnlyList<Guid>? PortfolioIds,
    IReadOnlyList<Guid>? TagIds,
    bool Untagged,
    bool AllTags,
    DateOnly? From,
    DateOnly? To,
    IReadOnlyList<JournalGroup>? Groups,
    string? AssetKey,
    string? Search,
    bool GroupByDay,
    int Page,
    int PageSize);
