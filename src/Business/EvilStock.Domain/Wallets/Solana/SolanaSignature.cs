namespace EvilBrains.EvilStock.Domain.Wallets.Solana;

/// <summary>
/// A transaction that touched the address, newest first.
/// </summary>
public sealed record SolanaSignature(string Signature, long Slot);
