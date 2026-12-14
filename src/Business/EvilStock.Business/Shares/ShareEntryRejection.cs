namespace EvilBrains.EvilStock.Business.Shares;

/// <summary>
/// The entry or the delete would leave fewer than no shares at the end of a day; the reason names the days.
/// </summary>
public sealed record ShareEntryRejection(string Reason);
