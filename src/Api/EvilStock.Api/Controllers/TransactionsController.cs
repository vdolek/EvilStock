using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Transfers;
using EvilBrains.EvilStock.Business.Transfers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/transactions/{transactionId:guid}")]
public class TransactionsController : ControllerBase
{
    /// <summary>
    /// Takes a transfer without its other side for a deposit or a withdrawal.
    /// </summary>
    [HttpPut("confirmation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> ConfirmTransaction([FromServices] ITransferDecisionService decisions, [FromRoute] Guid transactionId, CancellationToken token)
    {
        return this.Answer(await decisions.ConfirmTransfer(transactionId, token));
    }

    /// <summary>
    /// Takes back a confirmation, or an exchange by either of its transactions.
    /// </summary>
    [HttpDelete("confirmation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> DeleteTransactionConfirmation([FromServices] ITransferDecisionService decisions, [FromRoute] Guid transactionId, CancellationToken token)
    {
        return this.Answer(await decisions.TakeBackTransfer(transactionId, token));
    }

    /// <summary>
    /// Pairs a coin transfer out with a transfer in of another coin of the account, of the same day or the next.
    /// </summary>
    [HttpPut("exchange")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> ExchangeTransaction([FromServices] ITransferDecisionService decisions, [FromRoute] Guid transactionId, [FromBody] TransferExchange request, CancellationToken token)
    {
        return this.Answer(await decisions.ExchangeTransfer(transactionId, request.TransferInId, token));
    }

    private ActionResult Answer(TransferDecisionOutcome outcome)
    {
        return outcome switch
        {
            TransferDecisionOutcome.Done => this.NoContent(),
            TransferDecisionOutcome.NotFound => this.Problem(statusCode: StatusCodes.Status404NotFound, title: "The transaction does not exist"),
            TransferDecisionOutcome.NotOpen => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "The transaction is not a transfer waiting for its other side"),
            TransferDecisionOutcome.NotExchangeable => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "The transactions are not one coin given for another by one account"),
            TransferDecisionOutcome.NotConfirmed => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "The transaction is not confirmed"),
            _ => throw new UnreachableException(),
        };
    }
}
