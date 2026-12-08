using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Business.Investments;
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

    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<AccountItem>> CreateAccount([FromServices] IAccountService accounts, [FromBody] AccountCreate request, CancellationToken token)
    {
        var result = await accounts.CreateAccount(request, token);

        if (result is AccountItem created)
            return this.StatusCode(StatusCodes.Status201Created, created);

        if (result is AccountCreateFailure.DuplicateName)
            return this.Problem(statusCode: StatusCodes.Status409Conflict, title: "The platform already has an account of this name");

        var error = result switch
        {
            AccountCreateFailure.InvalidName => "The Name field must contain a non-whitespace character.",
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(nameof(AccountCreate.Name), error);

        return this.ValidationProblem(this.ModelState);
    }
}
