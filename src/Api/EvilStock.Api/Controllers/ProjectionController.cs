using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Projections;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Projections;
using EvilBrains.EvilStock.Domain.Projections;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/projection")]
public class ProjectionController : ControllerBase
{
    /// <summary>
    /// The projection of the selection, chosen as by the investment history, from today to <paramref name="to"/> with
    /// the <paramref name="deposits"/> and the mean return of the <paramref name="model"/>, anchored without it; its
    /// history starts at <paramref name="from"/>, or at the selection's first transaction without it.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<ProjectionItem>> GetProjection(
        [FromServices] IProjectionService projection,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] Guid[]? tagIds,
        [FromQuery] bool untagged,
        [FromQuery] bool allTags,
        [FromQuery] DateOnly? from,
        [FromQuery][BindRequired] DateOnly to,
        [FromQuery][BindRequired] DepositMode deposits,
        [FromQuery] ProjectionModel? model,
        CancellationToken token)
    {
        var result = await projection.GetProjection(new SelectionQuery(portfolioIds, tagIds, untagged, allTags), from, to, deposits, model ?? ProjectionModel.Anchored, token);

        if (result is ProjectionItem item)
            return this.Ok(item);

        var (field, error) = (ProjectionFailure)result.Value switch
        {
            ProjectionFailure.FromOutOfRange => ("from", "The from day must lie between 2000-01-01 and today."),
            ProjectionFailure.ToNotInFuture => ("to", "The to day must be after today."),
            ProjectionFailure.ToTooFar => ("to", "The to day must be at most 30 years after today."),
            ProjectionFailure.MixedSelection => ("portfolioIds", "Select portfolios or tags, not both."),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(field, error);

        return this.ValidationProblem(this.ModelState);
    }
}
