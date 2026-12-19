using EvilBrains.EvilStock.Api.Contract.Allocations;
using EvilBrains.EvilStock.Business.Allocations;
using EvilBrains.EvilStock.Business.Investments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/allocation")]
public class AllocationController : ControllerBase
{
    /// <summary>
    /// The value of the selection, chosen as by the investment history, split <paramref name="by"/> kind, platform,
    /// account, tag, portfolio or asset, day by day from the selection's first transaction without
    /// <paramref name="from"/>, to today without <paramref name="to"/>.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<AllocationItem>> GetAllocation(
        [FromServices] IAllocationService allocation,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] Guid[]? tagIds,
        [FromQuery] bool untagged,
        [FromQuery] bool allTags,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery][BindRequired] AllocationDimension by,
        CancellationToken token)
    {
        var result = await allocation.GetAllocation(new SelectionQuery(portfolioIds, tagIds, untagged, allTags), from, to, by, token);

        if (result is AllocationItem item)
            return this.Ok(item);

        return SelectionProblems.Problem(this, (InvestmentHistoryFailure)result.Value);
    }
}
