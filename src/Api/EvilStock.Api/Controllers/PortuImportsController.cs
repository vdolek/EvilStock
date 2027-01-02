using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Portu;
using EvilBrains.EvilStock.Business.Portu;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/accounts/{accountId:guid}/portu-imports")]
public class PortuImportsController : ControllerBase
{
    private const int MaxFileLength = 5 * 1024 * 1024;

    /// <summary>
    /// Imports the transaction export of the Portu account; a row it does not understand refuses the whole file, and a
    /// file that lacks rows already stored answers 409 until it is confirmed.
    /// </summary>
    [HttpPost("")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileLength + (64 * 1024))]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileLength + (64 * 1024))]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<PortuImportConfirmationItem>(StatusCodes.Status409Conflict, "application/json")]
    public async Task<ActionResult<PortuImportItem>> CreatePortuImport(
        [FromServices] IPortuImportService imports,
        [FromRoute] Guid accountId,
        [FromForm] PortuImportForm form,
        CancellationToken token)
    {
        var file = form.File;

        if (file.Length > MaxFileLength)
        {
            this.ModelState.AddModelError(nameof(file), "The file is larger than 5 MB.");

            return this.ValidationProblem(this.ModelState);
        }

        await using var content = file.OpenReadStream();

        var result = await imports.ImportPortu(accountId, content, form.AcceptMissing, token);

        if (result is PortuImportItem item)
            return this.StatusCode(StatusCodes.Status201Created, item);

        if (result is PortuImportConfirmationItem confirmation)
            return this.Conflict(confirmation);

        if (result is PortuImportFailure.AccountNotFound)
            return this.Problem(statusCode: StatusCodes.Status404NotFound, title: "The account does not exist");

        var (key, error) = result switch
        {
            PortuImportFailure.NotPortuAccount => (nameof(accountId), "The account is not a Portu account."),
            PortuImportRejection rejection => (nameof(file), string.Create(CultureInfo.InvariantCulture, $"Řádek {rejection.Line}: {rejection.Reason}")),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(key, error);

        return this.ValidationProblem(this.ModelState);
    }
}
