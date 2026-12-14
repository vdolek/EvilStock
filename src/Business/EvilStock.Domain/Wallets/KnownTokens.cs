namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// The tokens a wallet reads, known by their contract; a token of another contract is not read, whatever its name.
/// </summary>
public static class KnownTokens
{
    private static readonly KnownToken[] Tokens =
    [
        new(WalletNetwork.Ethereum, "0xccB365D2e11aE4D6d74715c680f56cf58bF4bF10", "WEPE", 18),
        new(WalletNetwork.BnbSmartChain, "0x0A8D6C86e1bcE73fE4D0bD531e1a567306836EA5", "COAI", 18),
    ];

    /// <summary>
    /// The known token of a contract on a network; the contract is hexadecimal in any case.
    /// </summary>
    public static KnownToken? TokenOrDefault(WalletNetwork network, string contract)
    {
        return Array.Find(Tokens, token => token.Network == network && string.Equals(token.Contract, contract, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The known tokens of a network.
    /// </summary>
    public static IReadOnlyList<KnownToken> TokensOf(WalletNetwork network)
    {
        return Array.FindAll(Tokens, token => token.Network == network);
    }
}
