using System.ComponentModel.DataAnnotations;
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
    /// A page of the uploads and downloads of the sources, of every source when none is given, newest first; without
    /// the successful downloads that added nothing when <paramref name="hideUnchanged"/>.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<ImportRunPageItem>> ListImportRuns(
        [FromServices] IImportRunService importRuns,
        [FromQuery(Name = "source")] DataSource[] sources,
        [FromQuery] bool hideUnchanged,
        [FromQuery][Range(1, 100_000)] int page = 1,
        [FromQuery][Range(1, 100)] int pageSize = 20,
        CancellationToken token = default)
    {
        var item = await importRuns.ListImportRuns(new ImportRunQuery(sources, hideUnchanged, page, pageSize), token);

        return this.Ok(item);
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
