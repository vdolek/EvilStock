namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The selection from the requested day, the selection from its first transaction, and each part from the requested day.
/// </summary>
public sealed record HistorySet(History Selected, History Total, IReadOnlyList<History> Parts);
