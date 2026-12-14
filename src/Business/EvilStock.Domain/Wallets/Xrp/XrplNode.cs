namespace EvilBrains.EvilStock.Domain.Wallets.Xrp;

/// <summary>
/// A ledger entry: a created one has its new fields, a modified or deleted one its final fields and the previous
/// values of those that changed.
/// </summary>
public sealed record XrplNode(string LedgerEntryType, XrplFields? NewFields = null, XrplFields? FinalFields = null, XrplFields? PreviousFields = null);
