using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Solana;
using NBitcoin.DataEncoders;

namespace EvilBrains.EvilStock.Business.Wallets.Solana;

/// <summary>
/// Reads a Solana address from a public node: its finalized transactions newer than the one the last download read
/// last, each from the change of the address's balance.
/// </summary>
internal sealed class SolanaReader(ISolanaClient client) : IWalletReader
{
    // Far beyond any wallet; a source that lists more is broken.
    private const int MaxSignatures = 10_000;

    public WalletNetwork Network => WalletNetwork.Solana;

    public async Task<WalletRead> Read(string address, string? cursor, CancellationToken token)
    {
        var until = SolanaCursor.SignatureOrDefault(cursor);
        var signatures = new List<SolanaSignature>();
        string? before = null;

        while (true)
        {
            var page = await client.ListSignatures(address, before, until, token);

            if (!page.TrueForAll(static signature => signature is not null && IsSignature(signature.Signature)))
                throw new FormatException("A signature is of another shape.");

            signatures.AddRange(page);

            if (signatures.Count > MaxSignatures || signatures.DistinctBy(static signature => signature.Signature, StringComparer.Ordinal).Take(signatures.Count + 1).Count() != signatures.Count)
                throw new FormatException("The signatures are beyond range or repeat.");

            if (page.Count < SolanaClient.PageSize)
                break;

            before = page[^1].Signature;
        }

        var moves = new List<ChainMove>();

        foreach (var signature in signatures)
        {
            var transaction = await client.GetTransaction(signature.Signature, token) ?? throw new FormatException("A listed transaction is unknown.");

            moves.AddRange(SolanaBooking.Book(address, signature.Signature, transaction));
        }

        var balance = await client.GetBalance(address, token);

        if (balance < 0)
            throw new FormatException("A balance is beyond range.");

        var newest = signatures.Count > 0 ? signatures[0].Signature : until;

        return new WalletRead(moves, [new CoinBalance(SolanaBooking.Coin, SolanaBooking.Quantity(balance))], JsonSerializer.Serialize(newest is null ? null : new SolanaCursor(newest)));
    }

    private static bool IsSignature(string signature)
    {
        try
        {
            return signature.Length <= 88 && Encoders.Base58.DecodeData(signature).Length == 64;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
