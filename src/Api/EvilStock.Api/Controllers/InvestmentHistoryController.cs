using System.Diagnostics;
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
    /// once, with a row a tag; else the <paramref name="portfolioIds"/>, every portfolio without any. From the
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
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken token)
    {
        var result = await history.GetInvestmentHistory(portfolioIds, tagIds, untagged, from, to, token);

        if (result is InvestmentHistoryItem item)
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
