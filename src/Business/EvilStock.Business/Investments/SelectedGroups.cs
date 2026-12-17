namespace EvilBrains.EvilStock.Business.Investments;

/// <summary>
/// The selected portfolios, and the tag groups they come from when tags select them.
/// </summary>
internal sealed record SelectedGroups(HashSet<Guid> PortfolioIds, List<TagGroup> Groups);
