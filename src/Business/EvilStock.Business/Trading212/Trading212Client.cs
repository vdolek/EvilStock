using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Domain.Trading212;

namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// Waits out the limit of each call: before a call whose last answer used the limit up, and once on an answer 429. Every
/// call carries the saved key.
/// </summary>
internal sealed class Trading212Client(HttpClient http, ISourceKeyStore keys, TimeProvider clock) : ITrading212Client
{
    private const string HistoryPath = "/api/v0/equity/history/";

    private const int PageSize = 50;

    // A longer reset than any limit of the API is no limit to wait for.
    private static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(2);

    private readonly ConcurrentDictionary<string, DateTimeOffset> resets = new(StringComparer.Ordinal);

    private AuthenticationHeaderValue? authorization;

    public async Task<bool> CheckKey(SourceSecret secret, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("api/v0/equity/account/summary", UriKind.Relative));

        request.Headers.Authorization = Authorization(secret);

        using var response = await http.SendAsync(request, token);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return false;

        response.EnsureSuccessStatusCode();

        return true;
    }

    public async Task<Trading212Summary> GetSummary(CancellationToken token)
    {
        return await this.Get<Trading212Summary>("summary", "api/v0/equity/account/summary", token);
    }

    public async Task<List<Trading212Pie>> ListPies(CancellationToken token)
    {
        return await this.Get<List<Trading212Pie>>("pies", "api/v0/equity/pies", token);
    }

    public async Task<Trading212PieDetail> GetPie(long pieId, CancellationToken token)
    {
        return await this.Get<Trading212PieDetail>("pie", string.Create(CultureInfo.InvariantCulture, $"api/v0/equity/pies/{pieId}"), token);
    }

    public async Task<List<Trading212Position>> ListPositions(CancellationToken token)
    {
        return await this.Get<List<Trading212Position>>("positions", "api/v0/equity/positions", token);
    }

    public async Task<List<Trading212TradableInstrument>> ListInstruments(CancellationToken token)
    {
        return await this.Get<List<Trading212TradableInstrument>>("instruments", "api/v0/equity/metadata/instruments", token);
    }

    public async Task<Trading212Page<JsonElement>> GetHistoryPage(string kind, string? nextPagePath, CancellationToken token)
    {
        var page = await this.ReadHistoryPage(kind, nextPagePath, token);

        if (page.Items.Count > PageSize)
            throw new FormatException("A history page holds more items than asked for.");

        return page;
    }

    private async Task<Trading212Page<JsonElement>> ReadHistoryPage(string kind, string? nextPagePath, CancellationToken token)
    {
        var path = HistoryPath + kind;

        if (nextPagePath is null)
            return await this.Get<Trading212Page<JsonElement>>(kind, string.Create(CultureInfo.InvariantCulture, $"{path[1..]}?limit={PageSize}"), token);

        // The key goes only to the history of the same kind on the configured host.
        var baseAddress = http.BaseAddress!;
        var next = new Uri(baseAddress, nextPagePath);

        if (!string.Equals(next.GetLeftPart(UriPartial.Authority), baseAddress.GetLeftPart(UriPartial.Authority), StringComparison.Ordinal)
            || !string.Equals(next.AbsolutePath, path, StringComparison.Ordinal))
        {
            throw new FormatException("The next page lies outside the history.");
        }

        return await this.Get<Trading212Page<JsonElement>>(kind, next.PathAndQuery[1..], token);
    }

    private async Task<T> Get<T>(string limit, string path, CancellationToken token)
    {
        var uri = new Uri(path, UriKind.Relative);

        for (var attempt = 0; ; attempt++)
        {
            if (this.resets.TryGetValue(limit, out var reset))
                await this.WaitUntil(reset, token);

            using var request = new HttpRequestMessage(HttpMethod.Get, uri);

            request.Headers.Authorization = await this.SavedAuthorization(token);

            using var response = await http.SendAsync(request, token);

            this.RecordLimit(limit, response);

            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt == 0)
                continue;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<T>(SourceJson.Options, token) ?? throw new JsonException("The answer is empty.");
        }
    }

    /// <summary>
    /// Remembers when the limit resets once the answer used it up.
    /// </summary>
    private void RecordLimit(string limit, HttpResponseMessage response)
    {
        var exhausted = response.StatusCode == HttpStatusCode.TooManyRequests
            || (Header(response, "x-ratelimit-remaining") is { } remaining && remaining <= 0);

        if (exhausted && Header(response, "x-ratelimit-reset") is { } reset)
            this.resets[limit] = DateTimeOffset.FromUnixTimeSeconds(reset);
        else
            this.resets.TryRemove(limit, out _);
    }

    private async Task WaitUntil(DateTimeOffset reset, CancellationToken token)
    {
        var wait = reset - clock.GetUtcNow() + TimeSpan.FromSeconds(1);

        if (wait > MaxWait)
            throw new HttpRequestException("The limit resets too late.", inner: null, HttpStatusCode.TooManyRequests);

        if (wait > TimeSpan.Zero)
            await Task.Delay(wait, clock, token);
    }

    private static AuthenticationHeaderValue Authorization(SourceSecret secret)
    {
        return new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{secret.ApiKey}:{secret.ApiSecret}")));
    }

    private async Task<AuthenticationHeaderValue> SavedAuthorization(CancellationToken token)
    {
        if (this.authorization is null)
        {
            var secret = await keys.FindSourceSecret(KeySource.Trading212, token) ?? throw new InvalidOperationException("The Trading 212 key is not set.");

            this.authorization = Authorization(secret);
        }

        return this.authorization;
    }

    private static long? Header(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) && long.TryParse(values.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }
}
