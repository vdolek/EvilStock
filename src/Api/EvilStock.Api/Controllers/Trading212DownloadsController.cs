using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Trading212;
using EvilBrains.EvilStock.Business.Trading212;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/trading212-downloads")]
public class Trading212DownloadsController : ControllerBase
{
    /// <summary>
    /// Whether the key is set, the last run, the next scheduled download and whether one runs.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<Trading212DownloadStateItem>> GetTrading212DownloadState([FromServices] ITrading212DownloadService downloads, CancellationToken token)
    {
        var item = await downloads.GetTrading212DownloadState(token);

        return this.Ok(item);
    }

    /// <summary>
    /// Asks for a download now; it runs in the background.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> CreateTrading212Download([FromServices] ITrading212DownloadService downloads, CancellationToken token)
    {
        return await downloads.RequestTrading212Download(token) switch
        {
            Trading212DownloadRequestOutcome.Requested => this.Accepted(),
            Trading212DownloadRequestOutcome.NotConfigured => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "The Trading 212 key is not set"),
            _ => throw new UnreachableException(),
        };
    }
}
