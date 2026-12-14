namespace EvilBrains.EvilStock.Domain.Wallets.Solana;

/// <summary>
/// The accounts of a transaction, those of its lookup tables included; the first pays the fee.
/// </summary>
public sealed record SolanaMessage(IReadOnlyList<SolanaAccountKey> AccountKeys);
