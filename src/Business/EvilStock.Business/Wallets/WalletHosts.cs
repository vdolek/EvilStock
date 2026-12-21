namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// The public sources the wallets are read from; a request to them holds an address.
/// </summary>
public static class WalletHosts
{
    public static readonly Uri Blockstream = new("https://blockstream.info/");

    public static readonly Uri Solana = new("https://api.mainnet-beta.solana.com/");

    public static readonly Uri Xrpl = new("https://xrplcluster.com/");

    public static readonly Uri NodeRealEthereum = new("https://eth-mainnet.nodereal.io/");

    public static readonly Uri NodeRealBnbSmartChain = new("https://bsc-mainnet.nodereal.io/");

    public static IReadOnlyList<Uri> All { get; } = [Blockstream, Solana, Xrpl, NodeRealEthereum, NodeRealBnbSmartChain];

    /// <summary>
    /// Whether the host is a NodeReal node, whose path holds the key.
    /// </summary>
    public static bool IsNodeReal(string host)
    {
        return string.Equals(host, NodeRealEthereum.Host, StringComparison.OrdinalIgnoreCase)
            || string.Equals(host, NodeRealBnbSmartChain.Host, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The name a host is spaced by: the NodeReal nodes share one plan and are spaced as one host.
    /// </summary>
    public static string SpacingKey(string host)
    {
        return IsNodeReal(host) ? NodeRealBnbSmartChain.Host : host;
    }

    /// <summary>
    /// The least time between two requests to a host beyond the configured one: the public Solana node refuses faster
    /// requests, and NodeReal's free plan allows a listing of transfers every two seconds.
    /// </summary>
    public static TimeSpan LeastSpacing(string host)
    {
        if (string.Equals(host, Solana.Host, StringComparison.OrdinalIgnoreCase))
            return TimeSpan.FromSeconds(1);

        return IsNodeReal(host) ? TimeSpan.FromSeconds(2) : TimeSpan.Zero;
    }
}
