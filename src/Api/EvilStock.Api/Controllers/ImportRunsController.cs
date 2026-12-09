using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Business.ImportRuns;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/import-runs")]
public class ImportRunsController : ControllerBase
{
    /// <summary>
    /// The 20 latest uploads and downloads, newest first.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ImportRunItem>>> ListImportRuns([FromServices] IImportRunService importRuns, CancellationToken token)
    {
        var items = await importRuns.ListImportRuns(token);

        return this.Ok(items);
    }
}
