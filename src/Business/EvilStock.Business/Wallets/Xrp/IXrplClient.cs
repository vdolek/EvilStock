using System.Text.Json;

namespace EvilBrains.EvilStock.Business.Wallets.Xrp;

internal interface IXrplClient
{
    /// <summary>
    /// A page of the account's transactions in the validated ledgers from <paramref name="fromLedger"/> on, newest
    /// first: the first without <paramref name="marker"/>, else the page it names.
    /// </summary>
    public Task<XrplAccountTransactions> ListTransactions(string address, long? fromLedger, JsonElement? marker, CancellationToken token);

    public Task<XrplAccountInfo> GetAccount(string address, CancellationToken token);
}
