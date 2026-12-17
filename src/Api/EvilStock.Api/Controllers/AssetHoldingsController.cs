using System.Diagnostics;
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
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken token)
    {
        var result = await holdings.GetAssetHoldings(portfolioIds, tagIds, untagged, from, to, token);

        if (result is AssetHoldingsItem item)
            return this.Ok(item);

        var (field, error) = result switch
        {
            InvestmentHistoryFailure.FromAfterTo => (nameof(from), "The from day must not be after the to day."),
            InvestmentHistoryFailure.FromOutOfRange => (nameof(from), "The range must lie between 2000-01-01 and today."),
            InvestmentHistoryFailure.ToOutOfRange => (nameof(to), "The range must lie between 2000-01-01 and today."),
            InvestmentHistoryFailure.MixedSelection => (nameof(portfolioIds), "Select portfolios or tags, not both."),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(field, error);

        return this.ValidationProblem(this.ModelState);
    }
}
