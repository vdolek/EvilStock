namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// The public sources the wallets are read from; a request to them holds an address.
/// </summary>
public static class WalletHosts
{
    public static readonly Uri Blockstream = new("https://blockstream.info/");

    public static readonly Uri Blockscout = new("https://eth.blockscout.com/");

    public static readonly Uri Solana = new("https://api.mainnet-beta.solana.com/");

    public static readonly Uri Xrpl = new("https://xrplcluster.com/");

    public static readonly Uri NodeReal = new("https://bsc-mainnet.nodereal.io/");

    public static IReadOnlyList<Uri> All { get; } = [Blockstream, Blockscout, Solana, Xrpl, NodeReal];

    /// <summary>
    /// The least time between two requests to a host beyond the configured one: the public Solana node refuses faster
    /// requests, and NodeReal's free plan allows a listing of transfers every two seconds.
    /// </summary>
    public static TimeSpan LeastSpacing(string host)
    {
        if (string.Equals(host, Solana.Host, StringComparison.OrdinalIgnoreCase))
            return TimeSpan.FromSeconds(1);

        return string.Equals(host, NodeReal.Host, StringComparison.OrdinalIgnoreCase) ? TimeSpan.FromSeconds(2) : TimeSpan.Zero;
    }
}
