namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// One page of a history; <c>NextPagePath</c> is the path of the next, none on the last.
/// </summary>
public sealed record Trading212Page<T>(IReadOnlyList<T> Items, string? NextPagePath = null);
