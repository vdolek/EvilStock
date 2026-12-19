namespace EvilBrains.EvilStock.Business.Investments;

/// <summary>
/// The portfolios a request selects: the <paramref name="PortfolioIds"/>, or the portfolios of the
/// <paramref name="TagIds"/>, with <paramref name="Untagged"/> those without a tag and with <paramref name="AllTags"/>
/// every tag.
/// </summary>
public sealed record SelectionQuery(IReadOnlyList<Guid>? PortfolioIds, IReadOnlyList<Guid>? TagIds, bool Untagged, bool AllTags)
{
    /// <summary>
    /// Whether the request selects portfolios together with tags.
    /// </summary>
    public bool IsMixed => (this.TagIds is { Count: > 0 } || this.Untagged || this.AllTags) && this.PortfolioIds is { Count: > 0 };
}
