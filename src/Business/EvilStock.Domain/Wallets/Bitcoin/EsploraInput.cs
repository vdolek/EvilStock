namespace EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

/// <summary>
/// The output an input spends; a coinbase input spends none.
/// </summary>
public sealed record EsploraInput(EsploraOutput? Prevout = null);
