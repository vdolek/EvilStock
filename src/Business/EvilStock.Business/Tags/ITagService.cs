using EvilBrains.EvilStock.Api.Contract.Tags;

namespace EvilBrains.EvilStock.Business.Tags;

/// <summary>
/// The tags that group portfolios.
/// </summary>
public interface ITagService
{
    /// <summary>
    /// By name.
    /// </summary>
    public Task<IReadOnlyList<TagItem>> ListTags(CancellationToken token);

    public Task<TagResult> CreateTag(TagCreate request, CancellationToken token);

    public Task<TagResult> RenameTag(Guid tagId, TagUpdate request, CancellationToken token);

    /// <summary>
    /// Replaces the portfolios of the tag.
    /// </summary>
    public Task<TagResult> SetTagPortfolios(Guid tagId, TagPortfolios request, CancellationToken token);

    /// <summary>
    /// Deletes the tag and keeps its portfolios; <see langword="null"/> when deleted.
    /// </summary>
    public Task<TagFailure?> DeleteTag(Guid tagId, CancellationToken token);
}
