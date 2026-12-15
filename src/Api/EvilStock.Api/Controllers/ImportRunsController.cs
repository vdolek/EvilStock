using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/import-runs")]
public class ImportRunsController : ControllerBase
{
    /// <summary>
    /// The 100 latest uploads and downloads of the sources, of every source when none is given, newest first.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ImportRunItem>>> ListImportRuns([FromServices] IImportRunService importRuns, [FromQuery(Name = "source")] DataSource[] sources, CancellationToken token)
    {
        var items = await importRuns.ListImportRuns(sources, token);

        return this.Ok(items);
    }

    /// <summary>
    /// Takes back the latest successful upload of an account.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DeleteImportRun([FromServices] IImportRunService importRuns, [FromRoute] Guid id, CancellationToken token)
    {
        var outcome = await importRuns.DeleteImportRun(id, token);

        return outcome switch
        {
            ImportRunDeleteOutcome.Deleted => this.NoContent(),
            ImportRunDeleteOutcome.NotFound => this.Problem(statusCode: StatusCodes.Status404NotFound, title: "The run does not exist"),
            ImportRunDeleteOutcome.NotDeletable => this.Problem(statusCode: StatusCodes.Status409Conflict, title: "Only the latest successful upload of an account can be deleted"),
            _ => throw new UnreachableException(),
        };
    }
}
