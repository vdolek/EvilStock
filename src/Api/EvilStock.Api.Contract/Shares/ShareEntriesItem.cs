namespace EvilBrains.EvilStock.Api.Contract.Shares;

/// <summary>
/// The employee shares of an account: the entries newest first and the shares held after the last of them.
/// </summary>
public sealed record ShareEntriesItem
{
    public required int Held { get; init; }

    public required IReadOnlyList<ShareEntryItem> Entries { get; init; }
}
