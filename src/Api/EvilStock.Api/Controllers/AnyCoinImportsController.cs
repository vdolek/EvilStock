using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.AnyCoin;
using EvilBrains.EvilStock.Business.AnyCoin;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/accounts/{accountId:guid}/anycoin-imports")]
public class AnyCoinImportsController : ControllerBase
{
    private const int MaxFileLength = 5 * 1024 * 1024;

    /// <summary>
    /// Imports the AnyCoin purchases sent to the Trezor account; a row it does not understand refuses the whole file.
    /// </summary>
    [HttpPost("")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileLength + (64 * 1024))]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileLength + (64 * 1024))]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AnyCoinImportItem>> CreateAnyCoinImport(
        [FromServices] IAnyCoinImportService imports,
        [FromRoute] Guid accountId,
        [FromForm] AnyCoinImportForm form,
        CancellationToken token)
    {
        var file = form.File;

        if (file.Length > MaxFileLength)
        {
            this.ModelState.AddModelError(nameof(file), "The file is larger than 5 MB.");

            return this.ValidationProblem(this.ModelState);
        }

        await using var content = file.OpenReadStream();

        var result = await imports.ImportAnyCoin(accountId, content, token);

        if (result is AnyCoinImportItem item)
            return this.StatusCode(StatusCodes.Status201Created, item);

        if (result is AnyCoinImportFailure.AccountNotFound)
            return this.Problem(statusCode: StatusCodes.Status404NotFound, title: "The account does not exist");

        var (key, error) = result switch
        {
            AnyCoinImportFailure.NotTrezorAccount => (nameof(accountId), "The account is not a Trezor account."),
            AnyCoinImportRejection rejection => (nameof(file), string.Create(CultureInfo.InvariantCulture, $"Řádek {rejection.Line}: {rejection.Reason}")),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(key, error);

        return this.ValidationProblem(this.ModelState);
    }
}
