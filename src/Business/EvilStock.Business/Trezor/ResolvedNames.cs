namespace EvilBrains.EvilStock.Business.Trezor;

/// <summary>
/// The id of each name and the names created.
/// </summary>
internal sealed record ResolvedNames(Dictionary<string, Guid> Ids, List<string> Created);
