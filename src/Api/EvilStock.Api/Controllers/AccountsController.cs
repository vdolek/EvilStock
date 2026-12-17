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
            return this.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Yahoo Finance is not available");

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
}
