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
    /// Every portfolio without <paramref name="portfolioIds"/>, from the selection's first transaction without
    /// <paramref name="from"/>, to today without <paramref name="to"/>.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<InvestmentHistoryItem>> GetInvestmentHistory(
        [FromServices] IInvestmentHistoryService history,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken token)
    {
        var result = await history.GetInvestmentHistory(portfolioIds, from, to, token);

        if (result is InvestmentHistoryItem item)
            return this.Ok(item);

        var error = result switch
        {
            InvestmentHistoryFailure.FromAfterTo => "The from day must not be after the to day.",
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(nameof(from), error);

        return this.ValidationProblem(this.ModelState);
    }
}
