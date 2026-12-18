using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Trezor;
using EvilBrains.EvilStock.Business.Trezor;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/accounts/{accountId:guid}/trezor-imports")]
public class TrezorImportsController : ControllerBase
{
    private const int MaxFileLength = 5 * 1024 * 1024;

    private const int MaxFiles = 20;

    private const int MaxRequestLength = (MaxFiles * MaxFileLength) + (256 * 1024);

    /// <summary>
    /// Imports the Trezor Suite exports of the Trezor account, one file an account of the wallet; a row any file does not
    /// understand refuses the whole upload.
    /// </summary>
    [HttpPost("")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestLength)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestLength)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TrezorImportItem>> CreateTrezorImport(
        [FromServices] ITrezorImportService imports,
        [FromRoute] Guid accountId,
        [FromForm] TrezorImportForm form,
        CancellationToken token)
    {
        var files = form.Files;

        if (files.Count is 0 or > MaxFiles)
        {
            this.ModelState.AddModelError(nameof(files), "Attach one to 20 files.");

            return this.ValidationProblem(this.ModelState);
        }

        if (files.Any(static file => file.Length > MaxFileLength))
        {
            this.ModelState.AddModelError(nameof(files), "A file is larger than 5 MB.");

            return this.ValidationProblem(this.ModelState);
        }

        var contents = new List<Stream>();

        try
        {
            foreach (var file in files)
                contents.Add(file.OpenReadStream());

            var result = await imports.ImportTrezor(accountId, files.Zip(contents, static (file, content) => new TrezorFile(file.FileName, content)).ToArray(), token);

            return this.Respond(result, accountId);
        }
        finally
        {
            foreach (var content in contents)
                await content.DisposeAsync();
        }
    }

    private ActionResult<TrezorImportItem> Respond(TrezorImportResult result, Guid accountId)
    {
        if (result is TrezorImportItem item)
            return this.StatusCode(StatusCodes.Status201Created, item);

        if (result is TrezorImportFailure.AccountNotFound)
            return this.Problem(statusCode: StatusCodes.Status404NotFound, title: "The account does not exist");

        var (key, error) = result switch
        {
            TrezorImportFailure.NotTrezorAccount => (nameof(accountId), "The account is not a Trezor account."),
            TrezorImportRejection rejection => ("files", string.Create(CultureInfo.InvariantCulture, $"{rejection.File}, řádek {rejection.Line}: {rejection.Reason}")),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(key, error);

        return this.ValidationProblem(this.ModelState);
    }
}
