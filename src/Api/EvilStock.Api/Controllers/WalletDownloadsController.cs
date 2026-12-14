using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Wallets;
using EvilBrains.EvilStock.Business.Wallets;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/wallet-downloads")]
public class WalletDownloadsController : ControllerBase
{
    /// <summary>
    /// The addresses entered, the last run, the next scheduled download and whether one runs.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<WalletDownloadStateItem>> GetWalletDownloadState([FromServices] IWalletDownloadService downloads, CancellationToken token)
    {
        return this.Ok(await downloads.GetWalletDownloadState(token));
    }

    /// <summary>
    /// Asks for a download of every Trezor account now; it runs in the background.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult> CreateWalletDownload([FromServices] IWalletDownloadService downloads, CancellationToken token)
    {
        return await downloads.RequestWalletDownload(token) switch
        {
            WalletDownloadRequestOutcome.Requested => this.Accepted(),
            WalletDownloadRequestOutcome.NoAddresses => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "No wallet address is entered"),
            _ => throw new UnreachableException(),
        };
    }
}
