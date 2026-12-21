namespace EvilBrains.EvilStock.Domain.Wallets.NodeReal;

/// <summary>
/// What a transaction paid as its node's receipt states: the gas it used and the price of a unit in wei, both
/// hexadecimal.
/// </summary>
public sealed record NodeRealReceipt(string GasUsed, string EffectiveGasPrice);
