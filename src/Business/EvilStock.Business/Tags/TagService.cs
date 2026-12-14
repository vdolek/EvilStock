using System.Linq.Expressions;
using EvilBrains.EvilStock.Api.Contract.Tags;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Tags;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace EvilBrains.EvilStock.Business.Tags;

internal sealed class TagService(ApplicationDbContext dbContext, ILogger<TagService> logger) : ITagService
{
    private static readonly Expression<Func<Tag, TagItem>> ToItem = static tag => new TagItem
    {
        Id = tag.Id,
        Name = tag.Name,
        PortfolioIds = tag.Portfolios
            .OrderBy(static portfolioTag => portfolioTag.PortfolioId)
            .Select(static portfolioTag => portfolioTag.PortfolioId)
            .ToList(),
    };

    public async Task<IReadOnlyList<TagItem>> ListTags(CancellationToken token)
    {
        return await dbContext.Tags
            .OrderBy(static tag => tag.Name)
            .Select(ToItem)
            .ToListAsync(token);
    }

    public async Task<TagResult> CreateTag(TagCreate request, CancellationToken token)
    {
        var name = TagName.ParseOrDefault(request.Name);

        if (name is null)
            return TagFailure.InvalidName;

        var tag = new Tag { Name = name };

        dbContext.Tags.Add(tag);

        try
        {
            await dbContext.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return TagFailure.DuplicateName;
        }

        logger.LogInformation("Tag {TagId} was created", tag.Id);

        return new TagItem { Id = tag.Id, Name = tag.Name, PortfolioIds = [] };
    }

    public async Task<TagResult> RenameTag(Guid tagId, TagUpdate request, CancellationToken token)
    {
        var name = TagName.ParseOrDefault(request.Name);

        if (name is null)
            return TagFailure.InvalidName;

        int renamed;

        try
        {
            renamed = await dbContext.Tags
                .Where(tag => tag.Id == tagId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static tag => tag.Name, name), token);
        }
        catch (PostgresException exception) when (exception is { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return TagFailure.DuplicateName;
        }

        if (renamed == 0)
            return TagFailure.TagNotFound;

        logger.LogInformation("Tag {TagId} was renamed", tagId);

        return await this.ReadTag(tagId, token);
    }

    public async Task<TagResult> SetTagPortfolios(Guid tagId, TagPortfolios request, CancellationToken token)
    {
        try
        {
            return await this.ReplaceTagPortfolios(tagId, request, token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent save added the same portfolio; the second attempt sees it.
            dbContext.ChangeTracker.Clear();
            return await this.ReplaceTagPortfolios(tagId, request, token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            dbContext.ChangeTracker.Clear();
            return await dbContext.Tags.AnyAsync(tag => tag.Id == tagId, token) ? TagFailure.PortfolioNotFound : TagFailure.TagNotFound;
        }
    }

    private async Task<TagResult> ReplaceTagPortfolios(Guid tagId, TagPortfolios request, CancellationToken token)
    {
        if (!await dbContext.Tags.AnyAsync(tag => tag.Id == tagId, token))
            return TagFailure.TagNotFound;

        var wanted = request.PortfolioIds.ToHashSet();
        var known = await dbContext.Portfolios.CountAsync(portfolio => wanted.Contains(portfolio.Id), token);

        if (known != wanted.Count)
            return TagFailure.PortfolioNotFound;

        var current = await dbContext.PortfolioTags
            .Where(portfolioTag => portfolioTag.TagId == tagId)
            .ToListAsync(token);

        dbContext.PortfolioTags.RemoveRange(current.Where(portfolioTag => !wanted.Contains(portfolioTag.PortfolioId)));

        var added = wanted
            .Except(current.Select(static portfolioTag => portfolioTag.PortfolioId))
            .Select(portfolioId => new PortfolioTag { TagId = tagId, PortfolioId = portfolioId });

        dbContext.PortfolioTags.AddRange(added);

        await dbContext.SaveChangesAsync(token);

        logger.LogInformation("Tag {TagId} has {PortfolioCount} portfolios", tagId, wanted.Count);

        return await this.ReadTag(tagId, token);
    }

    public async Task<TagFailure?> DeleteTag(Guid tagId, CancellationToken token)
    {
        var deleted = await dbContext.Tags
            .Where(tag => tag.Id == tagId)
            .ExecuteDeleteAsync(token);

        if (deleted == 0)
            return TagFailure.TagNotFound;

        logger.LogInformation("Tag {TagId} was deleted", tagId);

        return null;
    }

    private async Task<TagItem> ReadTag(Guid tagId, CancellationToken token)
    {
        return await dbContext.Tags
            .Where(tag => tag.Id == tagId)
            .Select(ToItem)
            .SingleAsync(token);
    }
}
