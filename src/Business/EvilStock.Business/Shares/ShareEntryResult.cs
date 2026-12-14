using EvilBrains.EvilStock.Api.Contract.Shares;

namespace EvilBrains.EvilStock.Business.Shares;

public readonly union ShareEntryResult(ShareEntryItem, ShareEntryFailure, ShareEntryRejection);
