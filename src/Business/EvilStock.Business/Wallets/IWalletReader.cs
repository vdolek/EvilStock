using EvilBrains.EvilStock.Domain.Wallets;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// Reads the confirmed transactions of an address of one network.
/// </summary>
internal interface IWalletReader
{
    public WalletNetwork Network { get; }

    /// <summary>
    /// The setting the reader needs and lacks, as the user knows it; none when it can read.
    /// </summary>
    public Task<string?> FindMissingSetting(CancellationToken token);

    /// <summary>
    /// The transactions since the cursor of the last download, or all of them without one; throws when the source fails.
    /// </summary>
    public Task<WalletRead> Read(string address, string? cursor, CancellationToken token);
}
