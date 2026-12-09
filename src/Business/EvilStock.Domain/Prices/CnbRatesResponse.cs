namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The answer of <c>api.cnb.cz/cnbapi/exrates/daily-year</c>.
/// </summary>
public sealed record CnbRatesResponse(IReadOnlyList<CnbRateResponse> Rates);
