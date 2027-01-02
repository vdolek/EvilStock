using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Shares;
using EvilBrains.EvilStock.Business.Shares;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/accounts/{accountId:guid}")]
public class ShareEntriesController : ControllerBase
{
    /// <summary>
    /// The employee shares entered into the account, newest first, the shares held and their value.
    /// </summary>
    [HttpGet("share-entries")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ShareEntriesItem>> ListShareEntries([FromServices] IShareEntryService shares, [FromRoute] Guid accountId, CancellationToken token)
    {
        return await shares.ListShareEntries(accountId, token) switch
        {
            ShareEntriesItem item => this.Ok(item),
            ShareEntryFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Adds the shares released on a day; the account may hold at most a million shares.
    /// </summary>
    [HttpPost("share-vestings")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ShareEntryItem>> CreateShareVesting([FromServices] IShareEntryService shares, [FromRoute] Guid accountId, [FromBody] ShareVestingCreate request, CancellationToken token)
    {
        return this.Created(await shares.AddVesting(accountId, request, token));
    }

    /// <summary>
    /// Adds a sale of shares and the withdrawal of its proceeds less the fee; it may not leave fewer than no shares
    /// held at the end of any day.
    /// </summary>
    [HttpPost("share-sales")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ShareEntryItem>> CreateShareSale([FromServices] IShareEntryService shares, [FromRoute] Guid accountId, [FromBody] ShareSaleCreate request, CancellationToken token)
    {
        return this.Created(await shares.AddSale(accountId, request, token));
    }

    /// <summary>
    /// Deletes a vesting, or a sale whole; it may not leave fewer than no shares held at the end of any day.
    /// </summary>
    [HttpDelete("share-entries/{entryId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> DeleteShareEntry([FromServices] IShareEntryService shares, [FromRoute] Guid accountId, [FromRoute] Guid entryId, CancellationToken token)
    {
        return await shares.DeleteShareEntry(accountId, entryId, token) switch
        {
            null => this.NoContent(),
            ShareEntryFailure failure => this.Fail(failure),
            ShareEntryRejection rejection => this.Reject(rejection),
        };
    }

    private ActionResult<ShareEntryItem> Created(ShareEntryResult result)
    {
        return result switch
        {
            ShareEntryItem item => this.StatusCode(StatusCodes.Status201Created, item),
            ShareEntryFailure failure => this.Fail(failure),
            ShareEntryRejection rejection => this.Reject(rejection),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The detail is the reason for the user.
    /// </summary>
    private ObjectResult Reject(ShareEntryRejection rejection)
    {
        return this.Problem(detail: rejection.Reason, statusCode: StatusCodes.Status409Conflict, title: "The account would hold fewer than no shares");
    }

    private ActionResult Fail(ShareEntryFailure failure)
    {
        var (status, title) = failure switch
        {
            ShareEntryFailure.AccountNotFound => (StatusCodes.Status404NotFound, "The account does not exist"),
            ShareEntryFailure.EntryNotFound => (StatusCodes.Status404NotFound, "The entry does not exist"),
            ShareEntryFailure.HoldingAboveLimit => (StatusCodes.Status409Conflict, "The account would hold more than 1000000 shares"),
            ShareEntryFailure.NotEmployeeSharesAccount or ShareEntryFailure.DayOutOfRange or ShareEntryFailure.QuantityTooPrecise or ShareEntryFailure.PriceTooPrecise
                or ShareEntryFailure.FeeTooPrecise or ShareEntryFailure.FeeNotBelowProceeds => (StatusCodes.Status400BadRequest, null),
            _ => throw new UnreachableException(),
        };

        if (status != StatusCodes.Status400BadRequest)
            return this.Problem(statusCode: status, title: title);

        var (key, error) = failure switch
        {
            ShareEntryFailure.NotEmployeeSharesAccount => ("accountId", "The account is not an employee shares account."),
            ShareEntryFailure.DayOutOfRange => (nameof(ShareSaleCreate.Day), "The day lies before 2000 or after today."),
            ShareEntryFailure.QuantityTooPrecise => (nameof(ShareSaleCreate.Quantity), "The quantity has more than 6 decimal places."),
            ShareEntryFailure.PriceTooPrecise => (nameof(ShareSaleCreate.PricePerShare), "The price has more than 6 decimal places."),
            ShareEntryFailure.FeeTooPrecise => (nameof(ShareSaleCreate.Fee), "The fee has more than 6 decimal places."),
            ShareEntryFailure.FeeNotBelowProceeds => (nameof(ShareSaleCreate.Fee), "The fee is not less than the proceeds."),
            ShareEntryFailure.AccountNotFound or ShareEntryFailure.EntryNotFound or ShareEntryFailure.HoldingAboveLimit => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(key, error);

        return this.ValidationProblem(this.ModelState);
    }
}
