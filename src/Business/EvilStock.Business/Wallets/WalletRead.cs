using EvilBrains.EvilStock.Domain.Wallets;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// What a download read of an address: the moves of the transactions since its cursor, its balance of each coin read and
/// the cursor the next download starts from.
/// </summary>
internal sealed record WalletRead(IReadOnlyList<ChainMove> Moves, IReadOnlyList<CoinBalance> Balances, string Cursor);
