namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// The public sources the wallets are read from; a request to them holds an address.
/// </summary>
public static class WalletHosts
{
    public static readonly Uri Mempool = new("https://mempool.space/");

    public static readonly Uri Blockscout = new("https://eth.blockscout.com/");

    public static readonly Uri Solana = new("https://api.mainnet-beta.solana.com/");

    public static readonly Uri Xrpl = new("https://xrplcluster.com/");

    /// <summary>
    /// The least time between two requests to a host beyond the configured one; the public Solana node refuses faster
    /// requests.
    /// </summary>
    public static TimeSpan LeastSpacing(string host)
    {
        return string.Equals(host, Solana.Host, StringComparison.OrdinalIgnoreCase) ? TimeSpan.FromSeconds(1) : TimeSpan.Zero;
    }

    public static IReadOnlyList<Uri> All { get; } = [Mempool, Blockscout, Solana, Xrpl];
}
