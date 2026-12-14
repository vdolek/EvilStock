using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

/// <summary>
/// The transfers and fees of an address in Blockscout's lists. A transaction the address sent pays its fee; one that
/// failed moves nothing else. A call within a transaction moves ether only where it succeeded, and its first call is
/// the transaction itself. A token counts only by a known contract.
/// </summary>
public static class BlockscoutTransfers
{
    public const string Coin = "ETH";

    private const int Decimals = 18;

    public static List<EvmTransfer> Transfers(
        IEnumerable<BlockscoutTransaction> transactions,
        IEnumerable<BlockscoutInternalTransaction> calls,
        IEnumerable<BlockscoutTokenTransfer> tokens)
    {
        var transfers = new List<EvmTransfer>();

        foreach (var transaction in transactions.Where(static transaction => transaction is { BlockNumber: not null, Timestamp: not null, Status: "ok" }))
            transfers.Add(new EvmTransfer(transaction.Hash, Day(transaction.Timestamp!.Value), Coin, transaction.From.Hash, transaction.To?.Hash, EvmBooking.Quantity(transaction.Value, Decimals)));

        foreach (var call in calls.Where(static call => call.Success && call.Index != 0))
            transfers.Add(new EvmTransfer(call.TransactionHash, Day(call.Timestamp), Coin, call.From?.Hash, call.To?.Hash, EvmBooking.Quantity(call.Value, Decimals)));

        foreach (var transfer in tokens)
        {
            if (KnownTokens.TokenOrDefault(WalletNetwork.Ethereum, transfer.Token.AddressHash) is { } token)
                transfers.Add(new EvmTransfer(transfer.TransactionHash, Day(transfer.Timestamp), token.Coin, transfer.From?.Hash, transfer.To?.Hash, EvmBooking.Quantity(transfer.Total.Value, token.Decimals)));
        }

        return transfers;
    }

    public static List<EvmFee> Fees(IEnumerable<BlockscoutTransaction> transactions, string own)
    {
        return
        [
            .. transactions
                .Where(transaction => transaction is { BlockNumber: not null, Timestamp: not null, Fee: not null }
                    && string.Equals(transaction.From.Hash, own, StringComparison.OrdinalIgnoreCase))
                .Select(static transaction => new EvmFee(transaction.Hash, Day(transaction.Timestamp!.Value), Coin, EvmBooking.Quantity(transaction.Fee!.Value, Decimals))),
        ];
    }

    private static DateOnly Day(DateTimeOffset timestamp)
    {
        return PragueCalendar.Day(timestamp);
    }
}
