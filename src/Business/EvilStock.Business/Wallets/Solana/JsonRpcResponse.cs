namespace EvilBrains.EvilStock.Business.Wallets.Solana;

/// <summary>
/// A JSON-RPC answer: its result, or the error of a call the node refused.
/// </summary>
internal sealed record JsonRpcResponse<T>(T? Result = default, JsonRpcError? Error = null);
