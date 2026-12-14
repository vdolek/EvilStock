using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

/// <summary>
/// The satoshis an address received and spent and the number of its transactions.
/// </summary>
public sealed record EsploraStats(
    [property: JsonPropertyName("funded_txo_sum")] long FundedTxoSum,
    [property: JsonPropertyName("spent_txo_sum")] long SpentTxoSum,
    [property: JsonPropertyName("tx_count")] int TxCount);
