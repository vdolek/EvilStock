namespace EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

/// <summary>
/// A transaction as the Esplora API of blockstream.info reports it; values and the fee in satoshis.
/// </summary>
public sealed record MempoolTransaction(
    string Txid,
    IReadOnlyList<MempoolInput> Vin,
    IReadOnlyList<MempoolOutput> Vout,
    long Fee,
    MempoolStatus Status);
