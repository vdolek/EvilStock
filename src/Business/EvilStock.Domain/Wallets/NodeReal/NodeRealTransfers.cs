using System.Diagnostics;
using System.Numerics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Wallets.NodeReal;

/// <summary>
/// The transfers and fees of an address in NodeReal's list. A transaction the address sent pays its gas, also where it
/// failed; a failed one moves nothing else. A transaction and a call move the network's coin; a token counts only by a
/// known contract.
/// </summary>
public static class NodeRealTransfers
{
    public const int Decimals = 18;

    public const string External = "external";

    public const string Internal = "internal";

    public const string Token = "20";

    private const int Succeeded = 1;

    /// <summary>
    /// The coin a transaction and a call of the network move.
    /// </summary>
    public static string Coin(WalletNetwork network)
    {
        return network switch
        {
            WalletNetwork.Ethereum => "ETH",
            WalletNetwork.BnbSmartChain => "BNB",
            WalletNetwork.Bitcoin or WalletNetwork.Solana or WalletNetwork.Xrp => throw new ArgumentOutOfRangeException(nameof(network), network, "NodeReal does not read the network."),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// What the transactions that succeeded move; a <see cref="FormatException"/> for a transfer of another category.
    /// </summary>
    public static List<EvmTransfer> Transfers(WalletNetwork network, IEnumerable<NodeRealTransfer> transfers)
    {
        return transfers
            .Where(static transfer => transfer.ReceiptsStatus == Succeeded)
            .Select(transfer => TransferOrDefault(network, transfer))
            .OfType<EvmTransfer>()
            .ToList();
    }

    /// <summary>
    /// The gas of each transaction the address sent; a <see cref="FormatException"/> for one without a gas price or the gas
    /// it used.
    /// </summary>
    public static List<EvmFee> Fees(WalletNetwork network, IEnumerable<NodeRealTransfer> transfers, string own)
    {
        return transfers
            .Where(transfer => string.Equals(transfer.Category, External, StringComparison.Ordinal) && string.Equals(transfer.From, own, StringComparison.OrdinalIgnoreCase))
            .Select(transfer => new EvmFee(transfer.Hash, Day(transfer), Coin(network), Fee(transfer)))
            .ToList();
    }

    /// <summary>
    /// Whether a transfer is booked: a transaction, a call or a token of a known contract.
    /// </summary>
    public static bool IsKept(WalletNetwork network, NodeRealTransfer transfer)
    {
        return transfer.Category is External or Internal
            || KnownTokens.TokenOrDefault(network, transfer.ContractAddress ?? "") is not null;
    }

    public static DateOnly Day(NodeRealTransfer transfer)
    {
        return PragueCalendar.Day(DateTimeOffset.FromUnixTimeSeconds(transfer.BlockTimeStamp));
    }

    /// <summary>
    /// What a transfer moves; none for a token of another contract.
    /// </summary>
    private static EvmTransfer? TransferOrDefault(WalletNetwork network, NodeRealTransfer transfer)
    {
        if (transfer.Category is External or Internal)
            return new EvmTransfer(transfer.Hash, Day(transfer), Coin(network), transfer.From, transfer.To, EvmBooking.HexQuantity(transfer.Value, Decimals));

        if (!string.Equals(transfer.Category, Token, StringComparison.Ordinal))
            throw new FormatException("A transfer is of another category.");

        return KnownTokens.TokenOrDefault(network, transfer.ContractAddress ?? "") is { } token
            ? new EvmTransfer(transfer.Hash, Day(transfer), token.Coin, transfer.From, transfer.To, EvmBooking.HexQuantity(transfer.Value, token.Decimals))
            : null;
    }

    private static decimal Fee(NodeRealTransfer transfer)
    {
        if (transfer.GasPrice is not { } price || transfer.GasUsed is not { } used)
            throw new FormatException("A transaction has no gas price or gas used.");

        return EvmBooking.Quantity((new BigInteger(price) * used).ToString(CultureInfo.InvariantCulture), Decimals);
    }
}
