namespace EvilBrains.EvilStock.Domain.Wallets.Solana;

/// <summary>
/// A transaction that touched the address, newest first, with the time of its block where the node knows it.
/// </summary>
public sealed record SolanaSignature(string Signature, long Slot, long? BlockTime = null);
