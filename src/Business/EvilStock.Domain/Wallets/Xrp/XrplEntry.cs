namespace EvilBrains.EvilStock.Domain.Wallets.Xrp;

/// <summary>
/// A transaction of the address with what it changed; only a validated one is final.
/// </summary>
public sealed record XrplEntry(XrplMeta Meta, XrplTransaction Tx, bool Validated);
