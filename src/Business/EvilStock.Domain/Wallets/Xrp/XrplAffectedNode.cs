namespace EvilBrains.EvilStock.Domain.Wallets.Xrp;

/// <summary>
/// A ledger entry the transaction created, modified or deleted.
/// </summary>
public sealed record XrplAffectedNode(XrplNode? CreatedNode = null, XrplNode? ModifiedNode = null, XrplNode? DeletedNode = null);
