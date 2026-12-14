namespace EvilBrains.EvilStock.Domain.Wallets.BnbSmartChain;

/// <summary>
/// A transfer as NodeReal lists it. <c>Category</c> is "external" for a transaction, "internal" for a call within one
/// and "20" for a token. <c>BlockNum</c> and <c>Value</c> are hexadecimal, <c>Value</c> in the smallest
/// unit; <c>BlockTimeStamp</c> is in Unix seconds. <c>ReceiptsStatus</c> is 1 where the transaction succeeded. The gas
/// price is in wei; a call has none. Every transfer carries <c>GasUsed</c>, <c>LogIndex</c> and <c>TraceIndex</c>.
/// </summary>
public sealed record NodeRealTransfer(
    string Category,
    string BlockNum,
    long BlockTimeStamp,
    string Hash,
    string From,
    string Value,
    int ReceiptsStatus,
    string? To = null,
    string? ContractAddress = null,
    long? GasPrice = null,
    long? GasUsed = null,
    long? LogIndex = null,
    long? TraceIndex = null);
