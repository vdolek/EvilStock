using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Stocks;
using EvilBrains.EvilStock.Business.Stocks;
using EvilBrains.EvilStock.Domain.Stocks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route(Path)]
public class StocksController : ControllerBase
{
    public const string Path = "api/stocks";

    /// <summary>
    /// The stocks Yahoo Finance offers for a name or a symbol, at most eight.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<StockOfferItem>>> SearchStocks(
        [FromServices] IStockService stocks,
        [FromQuery][Required][StringLength(StockQuery.MaxLength, MinimumLength = StockQuery.MinLength)] string query,
        CancellationToken token)
    {
        return await stocks.SearchStocks(query, token) switch
        {
            IReadOnlyList<StockOfferItem> offers => this.Ok(offers),
            StockFailure.SourceUnavailable => this.Unavailable(),
            StockFailure.NotFound => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The stock of a Yahoo Finance symbol with its last close and the portfolios holding it; 404 when Yahoo has no
    /// close of it, 422 when it is no stock or is quoted in a currency the evidence does not keep.
    /// </summary>
    [HttpGet("{symbol}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<StockItem>> GetStock([FromServices] IStockService stocks, [FromRoute][StringLength(StockSymbol.MaxLength)] string symbol, CancellationToken token)
    {
        return await stocks.GetStock(symbol, token) switch
        {
            StockItem stock => this.Ok(stock),
            StockFailure.NotFound => this.Problem(statusCode: StatusCodes.Status404NotFound, title: "Yahoo Finance has no prices of the stock"),
            StockFailure.SourceUnavailable => this.Unavailable(),
            StockRejection rejection => this.Problem(detail: rejection.Reason, statusCode: StatusCodes.Status422UnprocessableEntity, title: "The stock cannot be held"),
            _ => throw new UnreachableException(),
        };
    }

    private ObjectResult Unavailable()
    {
        return this.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Yahoo Finance is not available");
    }
}
