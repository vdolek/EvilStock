using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Greetings;
using EvilBrains.EvilStock.Business.Greetings;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/greetings")]
public class GreetingsController : ControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GreetingItem>>> ListGreetings([FromServices] IGreetingService greetings, CancellationToken token)
    {
        var items = await greetings.ListGreetings(token);

        return this.Ok(items);
    }

    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<GreetingItem>> CreateGreeting([FromServices] IGreetingService greetings, [FromBody] GreetingCreate request, CancellationToken token)
    {
        var result = await greetings.CreateGreeting(request, token);

        return result switch
        {
            GreetingItem created => this.StatusCode(StatusCodes.Status201Created, created),
            GreetingCreateFailure.InvalidText => this.InvalidTextProblem(),
            _ => throw new UnreachableException(),
        };
    }

    private ActionResult InvalidTextProblem()
    {
        this.ModelState.AddModelError(nameof(GreetingCreate.Text), "The Text field must contain a non-whitespace character.");

        return this.ValidationProblem(this.ModelState);
    }
}
