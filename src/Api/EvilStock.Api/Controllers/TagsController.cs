using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Tags;
using EvilBrains.EvilStock.Business.Tags;
using EvilBrains.EvilStock.Domain.Tags;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/tags")]
public class TagsController : ControllerBase
{
    /// <summary>
    /// Every tag by name, with its portfolios.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TagItem>>> ListTags([FromServices] ITagService tags, CancellationToken token)
    {
        return this.Ok(await tags.ListTags(token));
    }

    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<TagItem>> CreateTag([FromServices] ITagService tags, [FromBody] TagCreate request, CancellationToken token)
    {
        return await tags.CreateTag(request, token) switch
        {
            TagItem item => this.StatusCode(StatusCodes.Status201Created, item),
            TagFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    [HttpPut("{tagId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<TagItem>> RenameTag([FromServices] ITagService tags, [FromRoute] Guid tagId, [FromBody] TagUpdate request, CancellationToken token)
    {
        return await tags.RenameTag(tagId, request, token) switch
        {
            TagItem item => this.Ok(item),
            TagFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Replaces the portfolios of the tag.
    /// </summary>
    [HttpPut("{tagId:guid}/portfolios")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TagItem>> SetTagPortfolios([FromServices] ITagService tags, [FromRoute] Guid tagId, [FromBody] TagPortfolios request, CancellationToken token)
    {
        return await tags.SetTagPortfolios(tagId, request, token) switch
        {
            TagItem item => this.Ok(item),
            TagFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Deletes the tag; its portfolios stay.
    /// </summary>
    [HttpDelete("{tagId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult> DeleteTag([FromServices] ITagService tags, [FromRoute] Guid tagId, CancellationToken token)
    {
        return await tags.DeleteTag(tagId, token) is { } failure ? this.Fail(failure) : this.NoContent();
    }

    private ActionResult Fail(TagFailure failure)
    {
        var (status, title) = failure switch
        {
            TagFailure.TagNotFound => (StatusCodes.Status404NotFound, "The tag does not exist"),
            TagFailure.DuplicateName => (StatusCodes.Status409Conflict, "A tag of this name exists already"),
            TagFailure.InvalidName or TagFailure.PortfolioNotFound => (StatusCodes.Status400BadRequest, null),
            _ => throw new UnreachableException(),
        };

        if (status != StatusCodes.Status400BadRequest)
            return this.Problem(statusCode: status, title: title);

        var (key, error) = failure switch
        {
            TagFailure.InvalidName => (nameof(TagCreate.Name), $"The name must hold 1 to {TagName.MaxLength} characters and no control character."),
            TagFailure.PortfolioNotFound => (nameof(TagPortfolios.PortfolioIds), "A portfolio does not exist."),
            TagFailure.TagNotFound or TagFailure.DuplicateName => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(key, error);

        return this.ValidationProblem(this.ModelState);
    }
}
