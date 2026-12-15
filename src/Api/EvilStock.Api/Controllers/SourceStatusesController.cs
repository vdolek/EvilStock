using EvilBrains.EvilStock.Api.Contract.Sources;
using EvilBrains.EvilStock.Business.Sources;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/source-statuses")]
public class SourceStatusesController : ControllerBase
{
    /// <summary>
    /// The state of every source of data, in the order of the Import pages.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SourceStatusItem>>> ListSourceStatuses([FromServices] ISourceStatusService statuses, CancellationToken token)
    {
        var items = await statuses.ListSourceStatuses(token);

        return this.Ok(items);
    }
}
