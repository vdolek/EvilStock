using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Trading212;
using EvilBrains.EvilStock.Business.Trading212;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/trading212-events")]
public class Trading212EventsController : ControllerBase
{
    /// <summary>
    /// The spin-offs and mergers that wait to be entered and those entered.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<Trading212EventsItem>> ListTrading212Events([FromServices] ITrading212EventService events, CancellationToken token)
    {
        var item = await events.ListTrading212Events(token);

        return this.Ok(item);
    }

    /// <summary>
    /// Enters a waiting event.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> CreateTrading212Event([FromServices] ITrading212EventService events, [FromBody] Trading212EventSave request, CancellationToken token)
    {
        return this.Answer(await events.SaveTrading212Event(eventId: null, request, token));
    }

    /// <summary>
    /// Enters an entered event again.
    /// </summary>
    [HttpPut("{eventId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> UpdateTrading212Event([FromServices] ITrading212EventService events, [FromRoute] Guid eventId, [FromBody] Trading212EventSave request, CancellationToken token)
    {
        return this.Answer(await events.SaveTrading212Event(eventId, request, token));
    }

    /// <summary>
    /// Takes an entered event back; it waits again.
    /// </summary>
    [HttpDelete("{eventId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> DeleteTrading212Event([FromServices] ITrading212EventService events, [FromRoute] Guid eventId, CancellationToken token)
    {
        return this.Answer(await events.DeleteTrading212Event(eventId, token));
    }

    private ActionResult Answer(Trading212EventFailure? failure)
    {
        return failure switch
        {
            null => this.NoContent(),
            Trading212EventFailure.NotFound => this.Problem(statusCode: StatusCodes.Status404NotFound, title: "The event does not exist or waits no more"),
            Trading212EventFailure.DownloadRunning => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "A Trading 212 download runs"),
            Trading212EventFailure.SourceTitleNotHeld => this.Invalid(nameof(Trading212EventSave.FromAssetId), "The account does not hold the title before the day of the event."),
            Trading212EventFailure.NewTitleUnknown => this.Invalid(nameof(Trading212EventSave.ToTitle), "The new title is unknown or the same as the old one."),
            Trading212EventFailure.CostPercentOutOfRange => this.Invalid(nameof(Trading212EventSave.CostPercent), "The share of the cost is not between 0 and 100 percent."),
            Trading212EventFailure.QuantityOutOfRange => this.Invalid(nameof(Trading212EventSave.ToQuantity), "A quantity is missing, not positive or above the pieces held."),
            _ => throw new UnreachableException(),
        };
    }

    private ActionResult Invalid(string key, string error)
    {
        this.ModelState.AddModelError(key, error);

        return this.ValidationProblem(this.ModelState);
    }
}
