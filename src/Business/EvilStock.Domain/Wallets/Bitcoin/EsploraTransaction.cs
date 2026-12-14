namespace EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

/// <summary>
/// A transaction as the Esplora API of blockstream.info reports it; values and the fee in satoshis.
/// </summary>
public sealed record EsploraTransaction(
    string Txid,
    IReadOnlyList<EsploraInput> Vin,
    IReadOnlyList<EsploraOutput> Vout,
    long Fee,
    EsploraStatus Status);
