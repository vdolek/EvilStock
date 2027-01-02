using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Business.Taxes;
using EvilBrains.EvilStock.Domain.Taxes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/tax-report")]
public class TaxReportController : ControllerBase
{
    /// <summary>
    /// The tax report of the year, the current one without <paramref name="year"/>, at the rate kind, the year's chosen
    /// one or else the one with the lower estimate without <paramref name="rate"/>, and at the income tax rate of 15 or 23 percent, 23 without
    /// <paramref name="taxRate"/>. The year is one of the report's years.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<TaxReportItem>> GetTaxReport(
        [FromServices] ITaxReportService reports,
        [FromQuery] int? year,
        [FromQuery] TaxRateKind? rate,
        [FromQuery] int? taxRate,
        CancellationToken token)
    {
        var result = await reports.GetTaxReport(year, rate, taxRate, token);

        if (result is TaxReportItem item)
            return this.Ok(item);

        return this.Failure((TaxReportFailure)result.Value);
    }

    /// <summary>
    /// The tax report of the year, rate kind and tax rate as in the report, as a CSV of its sales, an XLSX workbook, or a full
    /// PDF or one for the tax office.
    /// </summary>
    [HttpGet("export")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult> ExportTaxReport(
        [FromServices] ITaxExportService exports,
        [FromQuery] int? year,
        [FromQuery] TaxRateKind? rate,
        [FromQuery] int? taxRate,
        [FromQuery][BindRequired] TaxExportFormat format,
        CancellationToken token)
    {
        var result = await exports.Export(year, rate, taxRate, format, token);

        if (result is TaxExportFile file)
            return this.File(file.Content, file.ContentType, file.FileName);

        return this.Failure((TaxReportFailure)result.Value);
    }

    /// <summary>
    /// Remembers the rate kind of a year of the report.
    /// </summary>
    [HttpPut("{year:int}/rate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult> ChooseTaxRate([FromServices] ITaxReportService reports, [FromRoute] int year, [FromBody] TaxRateSave request, CancellationToken token)
    {
        return await reports.ChooseRate(year, request.Kind, token) is { } failure ? this.Failure(failure) : this.NoContent();
    }

    private ActionResult Failure(TaxReportFailure failure)
    {
        var (key, message) = failure switch
        {
            TaxReportFailure.InvalidYear => ("year", "The year must be from the year of the first transaction to the current one."),
            TaxReportFailure.InvalidTaxRate => ("taxRate", "The tax rate must be 15 or 23."),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(key, message);

        return this.ValidationProblem(this.ModelState);
    }
}
