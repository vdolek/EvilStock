using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Api.Contract.Benchmarks;
using EvilBrains.EvilStock.Business.Benchmarks;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Domain.Benchmarks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/benchmark-comparison")]
public class BenchmarkComparisonController : ControllerBase
{
    public const int MaxBenchmarks = 3;

    /// <summary>
    /// The selection, chosen as by the investment history, against at most three <paramref name="benchmarks"/>, from
    /// the selection's first transaction without <paramref name="from"/>, to today without <paramref name="to"/>.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<BenchmarkComparisonItem>> GetBenchmarkComparison(
        [FromServices] IBenchmarkService comparison,
        [FromQuery] Guid[]? portfolioIds,
        [FromQuery] Guid[]? tagIds,
        [FromQuery] bool untagged,
        [FromQuery] bool allTags,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery][MaxLength(MaxBenchmarks)] Benchmark[]? benchmarks,
        CancellationToken token)
    {
        IReadOnlyList<Benchmark> chosen = benchmarks ?? [];
        var result = await comparison.GetBenchmarkComparison(new SelectionQuery(portfolioIds, tagIds, untagged, allTags), from, to, chosen, token);

        if (result is BenchmarkComparisonItem item)
            return this.Ok(item);

        return SelectionProblems.Problem(this, (InvestmentHistoryFailure)result.Value);
    }
}
