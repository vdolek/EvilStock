using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Business.Taxes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/accounts/{accountId:guid}/share-tax-years")]
public class ShareTaxYearsController : ControllerBase
{
    /// <summary>
    /// The years with grants or with their taxation set, newest first, and the setting each method starts with.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ShareTaxYearsItem>> ListShareTaxYears([FromServices] IShareTaxYearService years, [FromRoute] Guid accountId, CancellationToken token)
    {
        return await years.ListShareTaxYears(accountId, token) switch
        {
            ShareTaxYearsItem item => this.Ok(item),
            ShareTaxYearFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Sets how the grants of the year are taxed; the year is from 2000 to next year.
    /// </summary>
    [HttpPut("{year:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ShareTaxYearItem>> SetShareTaxYear(
        [FromServices] IShareTaxYearService years,
        [FromRoute] Guid accountId,
        [FromRoute] int year,
        [FromBody] ShareTaxYearSetting request,
        CancellationToken token)
    {
        return await years.SetShareTaxYear(accountId, year, request, token) switch
        {
            ShareTaxYearItem item => this.Ok(item),
            ShareTaxYearFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    [HttpDelete("{year:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult> DeleteShareTaxYear([FromServices] IShareTaxYearService years, [FromRoute] Guid accountId, [FromRoute] int year, CancellationToken token)
    {
        return await years.DeleteShareTaxYear(accountId, year, token) is { } failure ? this.Fail(failure) : this.NoContent();
    }

    private ActionResult Fail(ShareTaxYearFailure failure)
    {
        if (failure == ShareTaxYearFailure.InvalidYear)
        {
            this.ModelState.AddModelError("year", "The year must be from 2000 to next year.");

            return this.ValidationProblem(this.ModelState);
        }

        var title = failure switch
        {
            ShareTaxYearFailure.AccountNotFound => "The employee shares account does not exist",
            ShareTaxYearFailure.YearNotFound => "The year has no taxation set",
            ShareTaxYearFailure.InvalidYear => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };

        return this.Problem(statusCode: StatusCodes.Status404NotFound, title: title);
    }
}
