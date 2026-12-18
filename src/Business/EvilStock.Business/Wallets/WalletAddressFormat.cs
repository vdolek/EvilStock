using System.Buffers.Binary;
using System.Text;
using EvilBrains.EvilStock.Domain.Wallets;
using NBitcoin;
using NBitcoin.DataEncoders;
using Org.BouncyCastle.Crypto.Digests;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// The address of a network in the form its blockchain and the Trezor Suite export write it: Bitcoin the public key of
/// a native SegWit account (zpub), Ethereum and BNB Smart Chain with the EIP-55 checksum, Solana a public key in
/// base58, XRP a classic address.
/// </summary>
public static class WalletAddressFormat
{
    public const int MaxLength = 128;

    private const string BitcoinAlphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";

    private const string RippleAlphabet = "rpshnaf39wBUDNEGHJKLM4PQRST7VWXYZ2bcdeCg65jkm8oFqi1tuvAxyz";

    private const int ExtendedKeyLength = 78;

    private const int AccountDepth = 3;

    private const int VersionLength = 4;

    private const int ChildNumberOffset = 9;

    private const uint Hardened = 0x8000_0000;

    private static readonly byte[] ZpubVersion = [0x04, 0xB2, 0x47, 0x46];

    /// <summary>
    /// The canonical form of an address of the network; <see langword="null"/> when the text is no such address.
    /// </summary>
    public static string? CanonicalOrDefault(WalletNetwork network, string text)
    {
        var trimmed = text.Trim();

        if (trimmed.Length is 0 or > MaxLength)
            return null;

        return network switch
        {
            WalletNetwork.Bitcoin => BitcoinAccountKeyOrDefault(trimmed),
            WalletNetwork.Ethereum or WalletNetwork.BnbSmartChain => EvmOrDefault(trimmed),
            WalletNetwork.Solana => SolanaOrDefault(trimmed),
            WalletNetwork.Xrp => XrpOrDefault(trimmed),
            _ => null,
        };
    }

    /// <summary>
    /// The account key of a canonical Bitcoin entry.
    /// </summary>
    public static ExtPubKey BitcoinAccountKey(string zpub)
    {
        var data = Encoders.Base58Check.DecodeData(zpub);

        return new ExtPubKey(data.AsSpan(VersionLength));
    }

    /// <summary>
    /// The native SegWit address of an account key on the receiving or the change chain (BIP 84).
    /// </summary>
    public static string BitcoinAddress(ExtPubKey account, bool change, uint index)
    {
        return account
            .Derive(change ? 1u : 0u)
            .Derive(index)
            .PubKey
            .GetAddress(ScriptPubKeyType.Segwit, Network.Main)
            .ToString();
    }

    /// <summary>
    /// The address with the EIP-55 checksum of 20 bytes in hexadecimal.
    /// </summary>
    public static string EvmChecksum(string hex)
    {
        var lower = hex.ToLowerInvariant();
        var digest = new KeccakDigest(256);
        var input = Encoding.ASCII.GetBytes(lower);
        var hash = new byte[digest.GetDigestSize()];

        digest.BlockUpdate(input, 0, input.Length);
        digest.DoFinal(hash, 0);

        var address = new StringBuilder("0x", 42);

        for (var index = 0; index < lower.Length; index++)
        {
            var nibble = (index % 2 == 0 ? hash[index / 2] >> 4 : hash[index / 2]) & 0x0F;

            address.Append(nibble >= 8 ? char.ToUpperInvariant(lower[index]) : lower[index]);
        }

        return address.ToString();
    }

    /// <summary>
    /// The zpub of an account: three levels below the root, the last one hardened. An xpub does not say which script
    /// it derives, so it is refused.
    /// </summary>
    private static string? BitcoinAccountKeyOrDefault(string text)
    {
        byte[] data;

        try
        {
            data = Encoders.Base58Check.DecodeData(text);
        }
        catch (FormatException)
        {
            return null;
        }

        if (data.Length != ExtendedKeyLength
            || !data.AsSpan(0, VersionLength).SequenceEqual(ZpubVersion)
            || data[VersionLength] != AccountDepth
            || BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(ChildNumberOffset)) < Hardened)
        {
            return null;
        }

        try
        {
            _ = new ExtPubKey(data.AsSpan(VersionLength));
        }
        catch (FormatException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }

        return Encoders.Base58Check.EncodeData(data);
    }

    /// <summary>
    /// <c>0x</c> and 20 bytes in hexadecimal; mixed case must carry a valid checksum.
    /// </summary>
    private static string? EvmOrDefault(string text)
    {
        if (text.Length != 42 || !text.StartsWith("0x", StringComparison.Ordinal) || !text.Skip(2).All(char.IsAsciiHexDigit))
            return null;

        var hex = text[2..];
        var canonical = EvmChecksum(hex);
        var mixed = hex.Any(char.IsAsciiLetterLower) && hex.Any(char.IsAsciiLetterUpper);

        return !mixed || string.Equals(canonical, text, StringComparison.Ordinal) ? canonical : null;
    }

    /// <summary>
    /// A public key of 32 bytes in base58.
    /// </summary>
    private static string? SolanaOrDefault(string text)
    {
        var data = Base58OrDefault(text);

        return data is { Length: 32 } && string.Equals(Encoders.Base58.EncodeData(data), text, StringComparison.Ordinal) ? text : null;
    }

    /// <summary>
    /// A classic address: base58 in the XRP Ledger's alphabet of the account version, 20 bytes and the checksum.
    /// </summary>
    private static string? XrpOrDefault(string text)
    {
        if (!text.StartsWith('r', StringComparison.Ordinal) || !text.All(static character => RippleAlphabet.Contains(character, StringComparison.Ordinal)))
            return null;

        var bitcoin = new string(text.Select(static character => BitcoinAlphabet[RippleAlphabet.IndexOf(character, StringComparison.Ordinal)]).ToArray());

        try
        {
            var data = Encoders.Base58Check.DecodeData(bitcoin);

            return data is [0, ..] && data.Length == 21 && string.Equals(Encoders.Base58Check.EncodeData(data), bitcoin, StringComparison.Ordinal) ? text : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static byte[]? Base58OrDefault(string text)
    {
        if (!text.All(static character => BitcoinAlphabet.Contains(character, StringComparison.Ordinal)))
            return null;

        try
        {
            return Encoders.Base58.DecodeData(text);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
