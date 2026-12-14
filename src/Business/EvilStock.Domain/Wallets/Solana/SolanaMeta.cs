namespace EvilBrains.EvilStock.Domain.Wallets.Solana;

/// <summary>
/// The fee the first account paid and the balances of the accounts before and after, in lamports.
/// </summary>
public sealed record SolanaMeta(long Fee, IReadOnlyList<long> PreBalances, IReadOnlyList<long> PostBalances);
