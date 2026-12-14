using System.Text.Json;
using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

/// <summary>
/// A page of a list, newest first; <c>NextPageParams</c> is the query of the next page, none on the last.
/// </summary>
public sealed record BlockscoutPage<T>(
    IReadOnlyList<T> Items,
    [property: JsonPropertyName("next_page_params")] IReadOnlyDictionary<string, JsonElement>? NextPageParams = null);
