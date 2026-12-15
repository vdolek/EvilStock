using System.Text.Json;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Domain.Trading212;

namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// The read calls of the Trading 212 API; there is none that places or changes anything.
/// </summary>
internal interface ITrading212Client
{
    public Task<Trading212Summary> GetSummary(CancellationToken token);

    /// <summary>
    /// Whether Trading 212 accepts the key; throws when it cannot tell.
    /// </summary>
    public Task<bool> CheckKey(SourceSecret secret, CancellationToken token);

    public Task<List<Trading212Pie>> ListPies(CancellationToken token);

    public Task<Trading212PieDetail> GetPie(long pieId, CancellationToken token);

    public Task<List<Trading212Position>> ListPositions(CancellationToken token);

    public Task<List<Trading212TradableInstrument>> ListInstruments(CancellationToken token);

    /// <summary>
    /// The newest page of the history of <paramref name="kind"/> (orders, dividends or transactions), or the one
    /// <paramref name="nextPagePath"/> names; a path outside that history throws a <see cref="FormatException"/>.
    /// </summary>
    public Task<Trading212Page<JsonElement>> GetHistoryPage(string kind, string? nextPagePath, CancellationToken token);
}
