using System.Diagnostics;
using System.Net;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Stocks;
using EvilBrains.EvilStock.Business.Prices.Yahoo;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Stocks;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Stocks;

internal sealed class StockService(ApplicationDbContext dbContext, IYahooClient yahoo, TimeProvider clock) : IStockService
{
    // The days of closes a verification reads; they span any holiday.
    private const int RecentDays = 14;

    private static readonly Dictionary<string, Guid> Currencies = new(StringComparer.Ordinal)
    {
        ["CZK"] = Asset.CzkId,
        ["EUR"] = Asset.EurId,
        ["USD"] = Asset.UsdId,
    };

    public async Task<StockOffersResult> SearchStocks(string query, CancellationToken token)
    {
        try
        {
            var offers = await yahoo.SearchStocks(query.Trim(), token);

            return offers.ConvertAll(static offer => new StockOfferItem { Symbol = offer.Symbol, Name = offer.Name, Exchange = offer.Exchange });
        }
        catch (Exception exception) when (IsSourceFailure(exception) && !token.IsCancellationRequested)
        {
            return StockFailure.SourceUnavailable;
        }
    }

    public async Task<StockResult> GetStock(string symbol, CancellationToken token)
    {
        var result = await this.Verify(symbol, token);

        if (result is not VerifiedStock stock)
        {
            return result switch
            {
                StockFailure failure => failure,
                StockRejection rejection => rejection,
                _ => throw new UnreachableException(),
            };
        }

        var heldIn = await dbContext.Portfolios
            .Where(portfolio => dbContext.Entries.Any(entry => entry.Transaction!.PortfolioId == portfolio.Id
                && entry.Asset!.Kind == AssetKind.Stock
                && entry.Asset.PriceSource == PriceSource.Yahoo
                && entry.Asset.PriceSymbol == stock.Symbol))
            .OrderBy(static portfolio => portfolio.Account!.Platform)
            .ThenBy(static portfolio => portfolio.Account!.Name)
            .ThenBy(static portfolio => portfolio.Name)
            .Select(static portfolio => new StockHolderItem { Platform = portfolio.Account!.Platform, Account = portfolio.Account.Name, Portfolio = portfolio.Name })
            .ToListAsync(token);

        return new StockItem
        {
            Symbol = stock.Symbol,
            Name = stock.Chart.Name ?? stock.Symbol,
            Exchange = stock.Chart.Exchange,
            Currency = stock.Chart.Currency,
            Price = stock.Close.Close,
            PriceDay = stock.Close.Day,
            HeldIn = heldIn,
        };
    }

    public async Task<ShareAssetResult> ResolveShareAsset(string symbol, CancellationToken token)
    {
        var result = await this.Verify(symbol, token);

        if (result is not VerifiedStock stock)
        {
            return result switch
            {
                StockFailure failure => failure,
                StockRejection rejection => rejection,
                _ => throw new UnreachableException(),
            };
        }

        // An asset priced by the symbol comes first; one of the same symbol is the stock of an earlier account.
        var existing = await dbContext.Assets
            .Where(asset => asset.Kind == AssetKind.Stock
                && ((asset.PriceSource == PriceSource.Yahoo && asset.PriceSymbol == stock.Symbol) || asset.Symbol == stock.Symbol))
            .OrderBy(asset => asset.PriceSymbol == stock.Symbol ? 0 : 1)
            .ThenBy(static asset => asset.Id)
            .FirstOrDefaultAsync(token);

        if (existing is not null)
            return existing;

        var created = new Asset
        {
            Id = Guid.CreateVersion7(),
            Kind = AssetKind.Stock,
            Symbol = stock.Symbol,
            Name = stock.Chart.Name,
            Exchange = stock.Chart.Exchange,
            QuoteAssetId = Currencies[stock.Chart.Currency],
            PriceSource = PriceSource.Yahoo,
            PriceSymbol = stock.Symbol,
        };

        dbContext.Assets.Add(created);

        return created;
    }

    private static bool IsSourceFailure(Exception exception)
    {
        // An unreachable or slow source, or an answer of another shape.
        return exception is HttpRequestException
            or TaskCanceledException { InnerException: TimeoutException }
            or JsonException
            or FormatException
            or InvalidOperationException
            or ArgumentException
            or IndexOutOfRangeException
            or NullReferenceException;
    }

    /// <summary>
    /// The stock and its last close of the recent days, or why it is none.
    /// </summary>
    private async Task<StockVerification> Verify(string symbol, CancellationToken token)
    {
        if (StockSymbol.ParseOrDefault(symbol) is not { } parsed)
            return StockFailure.NotFound;

        PriceChart chart;

        try
        {
            chart = await yahoo.GetChart(parsed, PragueCalendar.Today(clock).AddDays(-RecentDays), token);
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return StockFailure.NotFound;
        }
        catch (Exception exception) when (IsSourceFailure(exception) && !token.IsCancellationRequested)
        {
            return StockFailure.SourceUnavailable;
        }

        if (!StockOffers.IsStock(chart.InstrumentType))
            return new StockRejection($"{parsed} není akcie.");

        if (!Currencies.ContainsKey(chart.Currency))
            return new StockRejection($"{parsed} se obchoduje v {chart.Currency}. Zatím jdou jen akcie v korunách, eurech a dolarech.");

        if (chart.Closes.Count == 0)
            return StockFailure.NotFound;

        return new VerifiedStock(parsed, chart, chart.Closes.MaxBy(static close => close.Day)!);
    }
}
