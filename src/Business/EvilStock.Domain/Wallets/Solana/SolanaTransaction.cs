namespace EvilBrains.EvilStock.Domain.Wallets.Solana;

/// <summary>
/// A finalized transaction; the balances in lamports follow the order of its accounts.
/// </summary>
public sealed record SolanaTransaction(long Slot, SolanaMeta Meta, SolanaBody Transaction, long? BlockTime = null);
