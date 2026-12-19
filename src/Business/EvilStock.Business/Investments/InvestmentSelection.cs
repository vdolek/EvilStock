using EvilBrains.EvilStock.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Investments;

/// <summary>
/// The portfolios a request selects and the range it asks for.
/// </summary>
internal static class InvestmentSelection
{
    public static readonly DateOnly FirstDay = new(2000, 1, 1);

    /// <summary>
    /// A failure of a range ending on <paramref name="lastDay"/>; none for a valid one.
    /// </summary>
    public static InvestmentHistoryFailure? RangeFailure(DateOnly? from, DateOnly lastDay, DateOnly today)
    {
        if (from < FirstDay)
            return InvestmentHistoryFailure.FromOutOfRange;

        if (lastDay < FirstDay || lastDay > today)
            return InvestmentHistoryFailure.ToOutOfRange;

        return from > lastDay ? InvestmentHistoryFailure.FromAfterTo : null;
    }

    /// <summary>
    /// Whether a request selects portfolios together with tags.
    /// </summary>
    public static bool IsMixed(IReadOnlyList<Guid>? portfolioIds, IReadOnlyList<Guid>? tagIds, bool untagged, bool allTags)
    {
        return (tagIds is { Count: > 0 } || untagged || allTags) && portfolioIds is { Count: > 0 };
    }

    /// <summary>
    /// The portfolios of the <paramref name="tagIds"/> and, when <paramref name="untagged"/>, those without a tag, with
    /// a group a tag; with <paramref name="allTags"/> every tag and the portfolios without a tag when there are some;
    /// else the <paramref name="portfolioIds"/>, every portfolio without any or without a tag.
    /// </summary>
    public static async Task<SelectedGroups> Resolve(
        ApplicationDbContext dbContext,
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        CancellationToken token)
    {
        if (tagIds is { Count: > 0 } || untagged || allTags)
        {
            var groups = await ListTagGroups(dbContext, tagIds ?? [], untagged || allTags, allTags, token);

            if (allTags)
                groups.RemoveAll(static group => group.TagId is null && group.PortfolioIds.Count == 0);

            // Without any tag, every tag is every portfolio, as without a selection.
            if (!allTags || groups.Exists(static group => group.TagId is not null))
                return new SelectedGroups(groups.SelectMany(static group => group.PortfolioIds).ToHashSet(), groups);
        }

        var selection = portfolioIds is { Count: > 0 }
            ? [.. portfolioIds]
            : await dbContext.Portfolios
                .Select(static portfolio => portfolio.Id)
                .ToHashSetAsync(token);

        return new SelectedGroups(selection, []);
    }

    /// <summary>
    /// The known requested tags, or all of them, by name with their portfolios, then the portfolios without a tag when
    /// requested.
    /// </summary>
    private static async Task<List<TagGroup>> ListTagGroups(ApplicationDbContext dbContext, IReadOnlyList<Guid> tagIds, bool untagged, bool allTags, CancellationToken token)
    {
        var groups = await dbContext.Tags
            .Where(tag => allTags || tagIds.Contains(tag.Id))
            .OrderBy(static tag => tag.Name)
            .Select(static tag => new TagGroup(
                tag.Id,
                tag.Name,
                tag.Portfolios
                    .OrderBy(static portfolioTag => portfolioTag.PortfolioId)
                    .Select(static portfolioTag => portfolioTag.PortfolioId)
                    .ToList()))
            .ToListAsync(token);

        if (!untagged)
            return groups;

        var portfolioIds = await dbContext.Portfolios
            .Where(portfolio => !dbContext.PortfolioTags.Any(portfolioTag => portfolioTag.PortfolioId == portfolio.Id))
            .Select(static portfolio => portfolio.Id)
            .ToListAsync(token);

        groups.Add(new TagGroup(TagId: null, Name: null, portfolioIds));

        return groups;
    }
}
