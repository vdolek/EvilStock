using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Business.Investments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/investment-history")]
public class InvestmentHistoryController : ControllerBase
{
    /// <summary>
    /// The portfolios of the <paramref name="tagIds"/> and, with <paramref name="untagged"/>, those without a tag, each
    /// once, with a row a tag; with <paramref name="allTags"/> every tag and the portfolios without one; else the
    /// <paramref name="portfolioIds"/>, every portfolio without any. From the
    /// selection's first transaction without <paramref name="from"/>, to today without <paramref name="to"/>.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<InvestmentHistoryItem>> GetInvestmentHistory(
        [FromServices] IInvestmentHistoryService history,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] Guid[]? tagIds,
        [FromQuery] bool untagged,
        [FromQuery] bool allTags,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken token)
    {
        var result = await history.GetInvestmentHistory(new SelectionQuery(portfolioIds, tagIds, untagged, allTags), from, to, token);

        if (result is InvestmentHistoryItem item)
            return this.Ok(item);

        return SelectionProblems.Problem(this, (InvestmentHistoryFailure)result.Value);
    }
}
