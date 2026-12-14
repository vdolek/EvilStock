using System.Text.Json;

namespace EvilBrains.EvilStock.Domain.Wallets.Xrp;

/// <summary>
/// The fields of a ledger entry read here; the balance of an account is a string of drops, of a trust line an object.
/// </summary>
public sealed record XrplFields(string? Account = null, JsonElement? Balance = null);
