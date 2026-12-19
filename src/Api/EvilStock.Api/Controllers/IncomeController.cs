using EvilBrains.EvilStock.Api.Contract.Incomes;
using EvilBrains.EvilStock.Business.Incomes;
using EvilBrains.EvilStock.Business.Investments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/income")]
public class IncomeController : ControllerBase
{
    /// <summary>
    /// The dividends, interest and staking rewards of the selection, chosen as by the investment history, by month and
    /// by asset with a forecast of the next 12 months, from the selection's first transaction without
    /// <paramref name="from"/>, to today without <paramref name="to"/>.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<IncomeItem>> GetIncome(
        [FromServices] IIncomeService income,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] Guid[]? tagIds,
        [FromQuery] bool untagged,
        [FromQuery] bool allTags,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken token)
    {
        var result = await income.GetIncome(new SelectionQuery(portfolioIds, tagIds, untagged, allTags), from, to, token);

        if (result is IncomeItem item)
            return this.Ok(item);

        return SelectionProblems.Problem(this, (InvestmentHistoryFailure)result.Value);
    }
}
