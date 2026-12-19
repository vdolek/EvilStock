using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Assets;
using EvilBrains.EvilStock.Business.Investments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/asset-holdings")]
public class AssetHoldingsController : ControllerBase
{
    /// <summary>
    /// The assets of the selection, chosen as by the investment history.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<AssetHoldingsItem>> GetAssetHoldings(
        [FromServices] IAssetHoldingService holdings,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] Guid[]? tagIds,
        [FromQuery] bool untagged,
        [FromQuery] bool allTags,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken token)
    {
        var result = await holdings.GetAssetHoldings(new SelectionQuery(portfolioIds, tagIds, untagged, allTags), from, to, token);

        if (result is AssetHoldingsItem item)
            return this.Ok(item);

        return SelectionProblems.Problem(this, (InvestmentHistoryFailure)result.Value);
    }
}
