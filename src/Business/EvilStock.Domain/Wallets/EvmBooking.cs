using System.Numerics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// The moves of an address on an EVM network. What reaches the address from elsewhere comes in, known by the address;
/// what leaves for elsewhere goes out; a transfer to itself is nothing. The parts of a transaction that move one coin
/// one way are one move, as the export sums its rows.
/// </summary>
public static class EvmBooking
{
    // A quantity bounded so it keeps its 18 places within a decimal.
    private static readonly BigInteger MaxUnits = BigInteger.Pow(10, 28);

    public static List<ChainMove> Book(string own, IEnumerable<EvmTransfer> transfers, IEnumerable<EvmFee> fees)
    {
        var moves = new List<ChainMove>();

        foreach (var fee in fees.Where(static fee => fee.Quantity > 0).DistinctBy(static fee => fee.TransactionId, StringComparer.Ordinal))
            moves.Add(new ChainMove(fee.TransactionId, fee.Day, fee.Coin, TransactionKind.Fee, -fee.Quantity, ""));

        var parts = transfers
            .Where(static transfer => transfer.Quantity > 0)
            .Select(transfer => (Transfer: transfer, In: Is(transfer.To, own), Out: Is(transfer.From, own)))
            .Where(static part => part.In != part.Out)
            .GroupBy(static part => (part.Transfer.TransactionId, part.Transfer.Coin, part.In));

        foreach (var part in parts)
        {
            var first = part.First().Transfer;
            var quantity = part.Sum(static item => item.Transfer.Quantity);

            moves.Add(part.Key.In
                ? new ChainMove(first.TransactionId, first.Day, first.Coin, TransactionKind.TransferIn, quantity, own)
                : new ChainMove(first.TransactionId, first.Day, first.Coin, TransactionKind.TransferOut, -quantity, ""));
        }

        return moves;
    }

    /// <summary>
    /// An amount of the smallest units as a quantity of the coin; a <see cref="FormatException"/> for one that is not a
    /// whole number from 0 to 10^28 units.
    /// </summary>
    public static decimal Quantity(string units, int decimals)
    {
        if (units.Length is 0 or > 29 || !units.All(char.IsAsciiDigit))
            throw new FormatException("An amount is not a whole number of units.");

        var value = BigInteger.Parse(units, CultureInfo.InvariantCulture);

        if (value > MaxUnits)
            throw new FormatException("An amount is beyond range.");

        return (decimal)value / (decimal)BigInteger.Pow(10, decimals);
    }

    /// <summary>
    /// An amount of the smallest units in hexadecimal, <c>0x</c> and up to 64 digits, as a quantity of the coin; a
    /// <see cref="FormatException"/> for another shape or one beyond 10^28 units.
    /// </summary>
    public static decimal HexQuantity(string units, int decimals)
    {
        return Quantity(HexUnits(units).ToString(CultureInfo.InvariantCulture), decimals);
    }

    /// <summary>
    /// A hexadecimal number of at most 32 bytes; a <see cref="FormatException"/> for one of another shape.
    /// </summary>
    public static BigInteger HexUnits(string units)
    {
        if (units.Length is < 3 or > 66 || !units.StartsWith("0x", StringComparison.Ordinal) || !units[2..].All(char.IsAsciiHexDigit))
            throw new FormatException("An amount is not a hexadecimal number of units.");

        return BigInteger.Parse("0" + units[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    }

    private static bool Is(string? address, string own)
    {
        return string.Equals(address, own, StringComparison.OrdinalIgnoreCase);
    }
}
