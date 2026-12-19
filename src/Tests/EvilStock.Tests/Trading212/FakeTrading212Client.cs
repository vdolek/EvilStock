using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Domain.Trading212;

namespace EvilBrains.EvilStock.Tests.Trading212;

/// <summary>
/// Answers the account set on it; each history comes in pages of the given size, the next named by its index.
/// </summary>
internal sealed class FakeTrading212Client : ITrading212Client
{
    public Trading212Summary Summary { get; set; } = new("CZK", new Trading212Cash(0, 0, 0));

    public List<Trading212PieDetail> Pies { get; } = [];

    public List<Trading212Position> Positions { get; } = [];

    public List<Trading212TradableInstrument> Instruments { get; } = [];

    /// <summary>
    /// Runs on every read of the instruments.
    /// </summary>
    public Action? Listing { get; set; }

    public Dictionary<string, List<object>> Histories { get; } = new(StringComparer.Ordinal) { ["orders"] = [], ["dividends"] = [], ["transactions"] = [] };

    public int PageSize { get; set; } = 50;

    /// <summary>
    /// The answer to a check of a key; none fails it as unreachable.
    /// </summary>
    public bool? AcceptsKey { get; set; } = true;

    public async Task<bool> CheckKey(SourceSecret secret, CancellationToken token)
    {
        return await (this.AcceptsKey is { } accepts ? Task.FromResult(accepts) : throw new HttpRequestException("Unreachable."));
    }

    public Exception? PositionsFailure { get; set; }

    public Exception? PiesFailure { get; set; }

    /// <summary>
    /// Every page names the same next page.
    /// </summary>
    public bool Endless { get; set; }

    public List<string> PageRequests { get; } = [];

    public async Task<Trading212Summary> GetSummary(CancellationToken token)
    {
        await Task.CompletedTask;

        return this.Summary;
    }

    public async Task<List<Trading212Pie>> ListPies(CancellationToken token)
    {
        await Task.CompletedTask;

        return this.PiesFailure is { } failure ? throw failure : this.Pies.ConvertAll(static pie => new Trading212Pie(pie.Settings.Id));
    }

    public async Task<Trading212PieDetail> GetPie(long pieId, CancellationToken token)
    {
        await Task.CompletedTask;

        return this.Pies.Single(pie => pie.Settings.Id == pieId);
    }

    public async Task<List<Trading212Position>> ListPositions(CancellationToken token)
    {
        await Task.CompletedTask;

        return this.PositionsFailure is { } failure ? throw failure : this.Positions;
    }

    public async Task<List<Trading212TradableInstrument>> ListInstruments(CancellationToken token)
    {
        await Task.CompletedTask;

        this.Listing?.Invoke();

        return this.Instruments;
    }

    public async Task<Trading212Page<JsonElement>> GetHistoryPage(string kind, string? nextPagePath, CancellationToken token)
    {
        await Task.CompletedTask;

        this.PageRequests.Add($"{kind}:{nextPagePath}");

        var index = nextPagePath is null ? 0 : int.Parse(nextPagePath, CultureInfo.InvariantCulture);
        var items = this.Histories[kind];
        var page = items
            .Skip(index * this.PageSize)
            .Take(this.PageSize)
            .Select(static item => JsonSerializer.SerializeToElement(item, item.GetType(), SourceJson.Options))
            .ToList();

        var last = (index + 1) * this.PageSize >= items.Count;
        var next = this.Endless || !last ? (this.Endless ? 1 : index + 1).ToString(CultureInfo.InvariantCulture) : null;

        return new Trading212Page<JsonElement>(page, next);
    }
}
