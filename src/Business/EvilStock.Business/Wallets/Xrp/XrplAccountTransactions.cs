using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets.Xrp;

namespace EvilBrains.EvilStock.Business.Wallets.Xrp;

/// <summary>
/// A page of the transactions of an account, newest first, with the marker of the next page; an <c>Error</c> where the
/// server refused, <c>actNotFound</c> for an account never funded.
/// </summary>
internal sealed record XrplAccountTransactions(IReadOnlyList<XrplEntry>? Transactions = null, JsonElement? Marker = null, string? Error = null);
