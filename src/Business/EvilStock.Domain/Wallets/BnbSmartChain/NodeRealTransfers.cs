using System.Numerics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Wallets.BnbSmartChain;

/// <summary>
/// The transfers and fees of an address in NodeReal's list. A transaction the address sent pays its gas, also where it
/// failed; a failed one moves nothing else. A transaction and a call move BNB; a token counts only by a known contract.
/// </summary>
public static class NodeRealTransfers
{
    public const string Coin = "BNB";

    public const int Decimals = 18;

    public const string External = "external";

    public const string Internal = "internal";

    public const string Token = "20";

    private const int Succeeded = 1;

    /// <summary>
    /// What the transactions that succeeded move; a <see cref="FormatException"/> for a transfer of another category.
    /// </summary>
    public static List<EvmTransfer> Transfers(IEnumerable<NodeRealTransfer> transfers)
    {
        return
        [
            .. transfers
                .Where(static transfer => transfer.ReceiptsStatus == Succeeded)
                .Select(TransferOrDefault)
                .OfType<EvmTransfer>(),
        ];
    }

    /// <summary>
    /// The gas of each transaction the address sent; a <see cref="FormatException"/> for one without a gas price or the gas
    /// it used.
    /// </summary>
    public static List<EvmFee> Fees(IEnumerable<NodeRealTransfer> transfers, string own)
    {
        return
        [
            .. transfers
                .Where(transfer => string.Equals(transfer.Category, External, StringComparison.Ordinal) && string.Equals(transfer.From, own, StringComparison.OrdinalIgnoreCase))
                .Select(static transfer => new EvmFee(transfer.Hash, Day(transfer), Coin, Fee(transfer))),
        ];
    }

    /// <summary>
    /// Whether a transfer is booked: a transaction, a call or a token of a known contract.
    /// </summary>
    public static bool IsKept(NodeRealTransfer transfer)
    {
        return transfer.Category is External or Internal
            || KnownTokens.TokenOrDefault(WalletNetwork.BnbSmartChain, transfer.ContractAddress ?? "") is not null;
    }

    public static DateOnly Day(NodeRealTransfer transfer)
    {
        return PragueCalendar.Day(DateTimeOffset.FromUnixTimeSeconds(transfer.BlockTimeStamp));
    }

    /// <summary>
    /// What a transfer moves; none for a token of another contract.
    /// </summary>
    private static EvmTransfer? TransferOrDefault(NodeRealTransfer transfer)
    {
        if (transfer.Category is External or Internal)
            return new EvmTransfer(transfer.Hash, Day(transfer), Coin, transfer.From, transfer.To, EvmBooking.HexQuantity(transfer.Value, Decimals));

        if (!string.Equals(transfer.Category, Token, StringComparison.Ordinal))
            throw new FormatException("A transfer is of another category.");

        return KnownTokens.TokenOrDefault(WalletNetwork.BnbSmartChain, transfer.ContractAddress ?? "") is { } token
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
