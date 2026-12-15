using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.SourceKeys;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Domain.SourceKeys;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route(Path)]
public class SourceKeysController : ControllerBase
{
    public const string Path = "api/source-keys";

    /// <summary>
    /// Whether each source has a key, never the key itself.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<SourceKeyListItem>> ListSourceKeys([FromServices] ISourceKeyService keys, CancellationToken token)
    {
        return this.Ok(await keys.ListSourceKeys(token));
    }

    /// <summary>
    /// Saves the Trading 212 key once Trading 212 accepts it.
    /// </summary>
    [HttpPut("trading212")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, "application/problem+json")]
    public async Task<ActionResult> SaveTrading212Key([FromServices] ISourceKeyService keys, [FromBody] Trading212KeySave request, CancellationToken token)
    {
        return this.Saved(await keys.SaveTrading212Key(request, token), nameof(Trading212KeySave.ApiKey));
    }

    /// <summary>
    /// Saves the NodeReal key once NodeReal accepts it.
    /// </summary>
    [HttpPut("node-real")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, "application/problem+json")]
    public async Task<ActionResult> SaveNodeRealKey([FromServices] ISourceKeyService keys, [FromBody] NodeRealKeySave request, CancellationToken token)
    {
        return this.Saved(await keys.SaveNodeRealKey(request, token), nameof(NodeRealKeySave.ApiKey));
    }

    /// <summary>
    /// Asks the source whether it accepts the saved key.
    /// </summary>
    [HttpPost("{source}/check")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway, "application/problem+json")]
    public async Task<ActionResult> CheckSourceKey([FromServices] ISourceKeyService keys, [FromRoute] KeySource source, CancellationToken token)
    {
        return await keys.CheckSourceKey(source, token) switch
        {
            SourceKeyCheckOutcome.Accepted => this.NoContent(),
            SourceKeyCheckOutcome.Rejected => this.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "The source refused the key"),
            SourceKeyCheckOutcome.Unreachable => this.Problem(statusCode: StatusCodes.Status502BadGateway, title: "The source could not be asked"),
            SourceKeyCheckOutcome.NotSet => this.Problem(statusCode: StatusCodes.Status404NotFound, title: "No readable key is saved"),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Deletes the key; the downloaded data stay.
    /// </summary>
    [HttpDelete("{source}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult> DeleteSourceKey([FromServices] ISourceKeyService keys, [FromRoute] KeySource source, CancellationToken token)
    {
        return await keys.DeleteSourceKey(source, token) switch
        {
            SourceKeyDeleteOutcome.Deleted => this.NoContent(),
            SourceKeyDeleteOutcome.NotSet => this.Problem(statusCode: StatusCodes.Status404NotFound, title: "No key is saved"),
            _ => throw new UnreachableException(),
        };
    }

    private ActionResult Saved(SourceKeySaveOutcome outcome, string key)
    {
        if (outcome == SourceKeySaveOutcome.Invalid)
        {
            this.ModelState.AddModelError(key, "The key has no valid shape.");

            return this.ValidationProblem();
        }

        return outcome switch
        {
            SourceKeySaveOutcome.Saved => this.NoContent(),
            SourceKeySaveOutcome.Rejected => this.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "The source refused the key"),
            SourceKeySaveOutcome.Unreachable => this.Problem(statusCode: StatusCodes.Status502BadGateway, title: "The source could not be asked"),
            SourceKeySaveOutcome.NoEncryptionKey => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "The deployment has no key to encrypt the key with"),
            SourceKeySaveOutcome.Invalid => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }
}
