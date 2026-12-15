using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Solana;
using NBitcoin.DataEncoders;

namespace EvilBrains.EvilStock.Business.Wallets.Solana;

/// <summary>
/// Reads a Solana address from a public node: its finalized transactions newer than the one the last download read
/// last, each from the change of the address's balance. A download reads at most the oldest 200 of them, so an address
/// with a long history comes in over several downloads.
/// </summary>
internal sealed class SolanaReader(ISolanaClient client) : IWalletReader
{
    // Far beyond any wallet; a source that lists more is broken.
    private const int MaxSignatures = 10_000;

    // One transaction a request; the reads of a network end within its deadline.
    private const int MaxTransactions = 200;

    private const string Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";

    public WalletNetwork Network => WalletNetwork.Solana;

    public Task<string?> FindMissingSetting(CancellationToken token)
    {
        return Task.FromResult<string?>(null);
    }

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

        var read = signatures.TakeLast(MaxTransactions).ToList();
        var moves = new List<ChainMove>();

        foreach (var signature in read)
        {
            var transaction = await client.GetTransaction(signature.Signature, token) ?? throw new FormatException("A listed transaction is unknown.");

            moves.AddRange(SolanaBooking.Book(address, signature, transaction));
        }

        var balance = await client.GetBalance(address, token);

        if (balance < 0)
            throw new FormatException("A balance is beyond range.");

        var newest = read.Count > 0 ? read[0].Signature : until;

        return new WalletRead(moves, [new CoinBalance(SolanaBooking.Coin, SolanaBooking.Quantity(balance))], JsonSerializer.Serialize(newest is null ? null : new SolanaCursor(newest)));
    }

    private static bool IsSignature(string signature)
    {
        try
        {
            return signature.Length <= 88
                && signature.All(static character => Alphabet.Contains(character, StringComparison.Ordinal))
                && Encoders.Base58.DecodeData(signature).Length == 64;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
