using EvilBrains.EvilStock.Api.Controllers;
using EvilBrains.EvilStock.Business.Stocks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class SourceProblemsTests
{
    [Test]
    public async Task AnUnavailableSourceIsMarkedForTheClient()
    {
        await using var services = new ServiceCollection().AddLogging().AddControllers().Services.BuildServiceProvider();
        var controller = new StocksController { ControllerContext = new() { HttpContext = new DefaultHttpContext { RequestServices = services } } };

        var answer = await controller.SearchStocks(new UnavailableStocks(), "test", CancellationToken.None);

        var problem = (ProblemDetails)((ObjectResult)answer.Result!).Value!;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(problem.Status, Is.EqualTo(StatusCodes.Status503ServiceUnavailable));
            Assert.That(problem.Type, Is.EqualTo("urn:evilstock:source-unavailable"), "the client knows the type");
        }
    }

    private sealed class UnavailableStocks : IStockService
    {
        public Task<StockOffersResult> SearchStocks(string query, CancellationToken token)
        {
            return Task.FromResult<StockOffersResult>(StockFailure.SourceUnavailable);
        }

        public Task<StockResult> GetStock(string symbol, CancellationToken token)
        {
            throw new NotSupportedException();
        }

        public Task<ShareAssetResult> ResolveShareAsset(string symbol, CancellationToken token)
        {
            throw new NotSupportedException();
        }
    }
}
