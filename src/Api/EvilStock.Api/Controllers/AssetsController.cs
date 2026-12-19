using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Assets;
using EvilBrains.EvilStock.Business.Investments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/assets/{key}")]
public class AssetsController : ControllerBase
{
    /// <summary>
    /// The asset of <paramref name="key"/> in the selection, chosen as by the investment history.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AssetDetailItem>> GetAssetDetail(
        [FromServices] IAssetDetailService assets,
        [FromRoute] string key,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] Guid[]? tagIds,
        [FromQuery] bool untagged,
        [FromQuery] bool allTags,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken token)
    {
        var result = await assets.GetAssetDetail(key, new SelectionQuery(portfolioIds, tagIds, untagged, allTags), from, to, token);

        if (result is AssetDetailItem item)
            return this.Ok(item);

        if (result is AssetDetailFailure.NotFound)
            return this.Problem(statusCode: StatusCodes.Status404NotFound, title: "The selection neither held nor moved the asset within the range");

        return SelectionProblems.Problem(this, (InvestmentHistoryFailure)result.Value);
    }
}
