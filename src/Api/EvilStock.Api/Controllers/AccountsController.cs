using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Business.Accounts;
using EvilBrains.EvilStock.Business.Stocks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AccountItem>>> ListAccounts([FromServices] IAccountService accounts, CancellationToken token)
    {
        var items = await accounts.ListAccounts(token);

        return this.Ok(items);
    }

    /// <summary>
    /// An employee shares account takes the stock of its share symbol, verified at Yahoo Finance.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<AccountItem>> CreateAccount([FromServices] IAccountService accounts, [FromBody] AccountCreate request, CancellationToken token)
    {
        var result = await accounts.CreateAccount(request, token);

        if (result is AccountItem created)
            return this.StatusCode(StatusCodes.Status201Created, created);

        if (result is StockRejection rejection)
            return this.Problem(detail: rejection.Reason, statusCode: StatusCodes.Status422UnprocessableEntity, title: "The stock cannot be held");

        if (result is AccountCreateFailure.DuplicateName)
            return this.Problem(statusCode: StatusCodes.Status409Conflict, title: "The platform already has an account of this name");

        if (result is AccountCreateFailure.ShareSourceUnavailable)
            return this.SourceUnavailable(StatusCodes.Status503ServiceUnavailable, "Yahoo Finance is not available");

        var (key, error) = result switch
        {
            AccountCreateFailure.InvalidName => (nameof(AccountCreate.Name), "The Name field must contain a non-whitespace character."),
            AccountCreateFailure.ShareMissing => (nameof(AccountCreate.ShareSymbol), "An employee shares account needs a stock."),
            AccountCreateFailure.ShareNotAllowed => (nameof(AccountCreate.ShareSymbol), "Only an employee shares account has a stock."),
            AccountCreateFailure.ShareNotFound => (nameof(AccountCreate.ShareSymbol), "Yahoo Finance has no prices of the stock."),
            AccountCreateFailure.DuplicateName or AccountCreateFailure.ShareSourceUnavailable => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(key, error);

        return this.ValidationProblem(this.ModelState);
    }

    /// <summary>
    /// A Trading 212 account keeps the name its download finds it by.
    /// </summary>
    [HttpPut("{accountId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<AccountItem>> RenameAccount([FromServices] IAccountService accounts, [FromRoute] Guid accountId, [FromBody] AccountUpdate request, CancellationToken token)
    {
        return await accounts.RenameAccount(accountId, request, token) switch
        {
            AccountItem item => this.Ok(item),
            AccountFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// What a delete of the account takes with it.
    /// </summary>
    [HttpGet("{accountId:guid}/deletion")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AccountDeletionItem>> PreviewAccountDelete([FromServices] IAccountDeletionService deletion, [FromRoute] Guid accountId, CancellationToken token)
    {
        return await deletion.PreviewAccountDelete(accountId, token) switch
        {
            AccountDeletionItem item => this.Ok(item),
            AccountFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Deletes the account with its portfolios, transactions, runs, wallet addresses and share taxation.
    /// </summary>
    [HttpDelete("{accountId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> DeleteAccount([FromServices] IAccountDeletionService deletion, [FromRoute] Guid accountId, CancellationToken token)
    {
        return await deletion.DeleteAccount(accountId, token) is { } failure ? this.Fail(failure) : this.NoContent();
    }

    private ActionResult Fail(AccountFailure failure)
    {
        if (failure == AccountFailure.InvalidName)
        {
            this.ModelState.AddModelError(nameof(AccountUpdate.Name), "The Name field must contain a non-whitespace character.");

            return this.ValidationProblem(this.ModelState);
        }

        return failure switch
        {
            AccountFailure.NotFound => this.Problem(statusCode: StatusCodes.Status404NotFound, title: "The account does not exist"),
            AccountFailure.DuplicateName => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "The platform already has an account of this name"),
            AccountFailure.NotRenamable => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "A Trading 212 account cannot be renamed"),
            AccountFailure.DownloadRunning => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "A download of the account is running"),
            AccountFailure.InvalidName => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }
}
