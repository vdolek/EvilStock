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
