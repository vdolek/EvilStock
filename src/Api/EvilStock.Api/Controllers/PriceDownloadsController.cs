using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Business.Prices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/price-downloads")]
public class PriceDownloadsController : ControllerBase
{
    /// <summary>
    /// The last run of each source and the next scheduled download.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<PriceDownloadStateItem>> GetPriceDownloadState([FromServices] IPriceDownloadService downloads, CancellationToken token)
    {
        var item = await downloads.GetPriceDownloadState(token);

        return this.Ok(item);
    }

    /// <summary>
    /// Downloads now and answers per source; skipped while another instance is downloading or within a minute of the last download.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<PriceDownloadItem>> CreatePriceDownload([FromServices] IPriceDownloadService downloads, CancellationToken token)
    {
        var item = await downloads.DownloadPrices(PriceDownloadTrigger.Manual, token);

        return this.Ok(item);
    }
}
