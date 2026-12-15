using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Api.Contract.Transfers;
using EvilBrains.EvilStock.Business.Transfers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/transfers")]
public class TransfersController : ControllerBase
{
    /// <summary>
    /// A page of the transfers without their other side the user has not decided about, newest first.
    /// </summary>
    [HttpGet("unpaired")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<OpenTransferPageItem>> ListUnpairedTransfers(
        [FromServices] ITransferListService transfers,
        [FromQuery][Range(1, 100_000)] int page = 1,
        [FromQuery][Range(1, 100)] int pageSize = 20,
        CancellationToken token = default)
    {
        return this.Ok(await transfers.ListUnpairedTransfers(page, pageSize, token));
    }

    /// <summary>
    /// A page of the transfers the user confirmed or paired as an exchange, newest first.
    /// </summary>
    [HttpGet("confirmed")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<ConfirmedTransferPageItem>> ListConfirmedTransfers(
        [FromServices] ITransferListService transfers,
        [FromQuery][Range(1, 100_000)] int page = 1,
        [FromQuery][Range(1, 100)] int pageSize = 20,
        CancellationToken token = default)
    {
        return this.Ok(await transfers.ListConfirmedTransfers(page, pageSize, token));
    }

    /// <summary>
    /// A page of the transfers the application paired by itself, newest first.
    /// </summary>
    [HttpGet("paired")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PairedTransferPageItem>> ListPairedTransfers(
        [FromServices] ITransferListService transfers,
        [FromQuery][Range(1, 100_000)] int page = 1,
        [FromQuery][Range(1, 100)] int pageSize = 20,
        CancellationToken token = default)
    {
        return this.Ok(await transfers.ListPairedTransfers(page, pageSize, token));
    }
}
