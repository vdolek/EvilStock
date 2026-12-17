using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Transactions;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Transactions;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/transactions")]
public class TransactionListController : ControllerBase
{
    /// <summary>
    /// The transactions of the selection, chosen as by the investment history, the newest first: of the
    /// <paramref name="groups"/>, of the asset of <paramref name="assetKey"/>, holding <paramref name="search"/>, with a
    /// row a day, kind, asset and portfolio by <paramref name="groupByDay"/>; one page of them.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<TransactionListItem>> GetTransactions(
        [FromServices] ITransactionListService transactions,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] Guid[]? tagIds,
        [FromQuery] bool untagged,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] JournalGroup[]? groups,
        [FromQuery][MaxLength(80)] string? assetKey,
        [FromQuery][MaxLength(100)] string? search,
        [FromQuery] bool groupByDay,
        CancellationToken token,
        [FromQuery][Range(1, int.MaxValue)] int page = 1,
        [FromQuery][Range(1, 100)] int pageSize = 50)
    {
        var result = await transactions.GetTransactions(new TransactionListQuery(portfolioIds, tagIds, untagged, from, to, groups, assetKey, search, groupByDay, page, pageSize), token);

        if (result is TransactionListItem item)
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
